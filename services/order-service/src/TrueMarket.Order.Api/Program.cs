using Confluent.Kafka;
using Confluent.Kafka.Admin;
using FluentValidation;
using MassTransit;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;
using Serilog.Events;
using TrueMarket.Contracts.Events;
using TrueMarket.Infrastructure.Extensions;
using TrueMarket.Infrastructure.Middleware;
using TrueMarket.Order.Api.Auth;
using TrueMarket.Order.Api.Endpoints;
using TrueMarket.Order.Application.Commands;
using TrueMarket.Order.Application.Interfaces;
using TrueMarket.Order.Application.Validators;
using TrueMarket.Order.Infrastructure.Messaging;
using TrueMarket.Order.Infrastructure.Messaging.Consumers;
using TrueMarket.Order.Infrastructure.Persistence;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Information)
    .Enrich.FromLogContext()
    .Enrich.WithEnvironmentName()
    .Enrich.WithMachineName()
    .WriteTo.Console(outputTemplate:
        "[{Timestamp:HH:mm:ss} {Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}")
    .CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    // ── Serilog ───────────────────────────────────────────────────────────────
    builder.Host.UseSerilog((ctx, services, cfg) =>
    {
        cfg.ReadFrom.Configuration(ctx.Configuration)
           .ReadFrom.Services(services)
           .Enrich.FromLogContext()
           .Enrich.WithEnvironmentName()
           .WriteTo.Console();

    });

    // ── Configuration ─────────────────────────────────────────────────────────
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
    var kafkaBootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:9092";
    var jwtAuthority = builder.Configuration["Jwt:Authority"]!;
    var jwtAudience = builder.Configuration["Jwt:Audience"] ?? "truemarketplace";

    // ── EF Core (Aurora PostgreSQL) ───────────────────────────────────────────
    builder.Services.AddDbContext<OrderDbContext>(options =>
    {
        options.UseNpgsql(connectionString, npgsql =>
        {
            npgsql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), null);
            npgsql.CommandTimeout(30);
        });
    });

    // ── MediatR + FluentValidation ────────────────────────────────────────────
    builder.Services.AddMediatR(cfg =>
        cfg.RegisterServicesFromAssembly(typeof(PlaceOrderCommand).Assembly));

    builder.Services.AddValidatorsFromAssembly(typeof(PlaceOrderValidator).Assembly);

    // ── JSON serialisation ────────────────────────────────────────────────────
    builder.Services.ConfigureHttpJsonOptions(options =>
        options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    // ── Repositories & Services ───────────────────────────────────────────────
    builder.Services.AddScoped<IOrderRepository, OrderRepository>();
    builder.Services.AddScoped<IEventPublisher, MassTransitEventPublisher>();

    // ── MassTransit + Kafka ───────────────────────────────────────────────────
    builder.Services.AddMassTransit(x =>
    {
        x.AddConsumer<PaymentSucceededConsumer>();
        x.AddConsumer<PaymentFailedConsumer>();
        x.AddConsumer<ShipmentCreatedConsumer>();
        x.AddConsumer<ShipmentShippedConsumer>();
        x.AddConsumer<ShipmentDeliveredConsumer>();

        x.UsingInMemory(); // fallback for DI — actual transport below

        x.AddRider(rider =>
        {
            rider.AddConsumer<PaymentSucceededConsumer>();
            rider.AddConsumer<PaymentFailedConsumer>();
            rider.AddConsumer<ShipmentCreatedConsumer>();
            rider.AddConsumer<ShipmentShippedConsumer>();
            rider.AddConsumer<ShipmentDeliveredConsumer>();

            rider.AddProducer<OrderPlacedEvent>("order.placed");
            rider.AddProducer<OrderConfirmedEvent>("order.confirmed");
            rider.AddProducer<OrderCancelledEvent>("order.cancelled");

            rider.UsingKafka((ctx, k) =>
            {
                k.Host(kafkaBootstrapServers);

                k.TopicEndpoint<PaymentSucceededEvent>("payment.succeeded", "order-service", e =>
                {
                    e.ConfigureConsumer<PaymentSucceededConsumer>(ctx);
                    e.UseMessageRetry(r => r.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2)));
                });

                k.TopicEndpoint<PaymentFailedEvent>("payment.failed", "order-service", e =>
                {
                    e.ConfigureConsumer<PaymentFailedConsumer>(ctx);
                    e.UseMessageRetry(r => r.Exponential(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(2)));
                });

                k.TopicEndpoint<ShipmentCreatedEvent>("shipment.created", "order-service", e =>
                {
                    e.ConfigureConsumer<ShipmentCreatedConsumer>(ctx);
                    e.UseMessageRetry(r => r.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2)));
                });

                k.TopicEndpoint<ShipmentShippedEvent>("shipment.shipped", "order-service", e =>
                {
                    e.ConfigureConsumer<ShipmentShippedConsumer>(ctx);
                    e.UseMessageRetry(r => r.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2)));
                });

                k.TopicEndpoint<ShipmentDeliveredEvent>("shipment.delivered", "order-service", e =>
                {
                    e.ConfigureConsumer<ShipmentDeliveredConsumer>(ctx);
                    e.UseMessageRetry(r => r.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2)));
                });
            });
        });
    });

    // ── Authentication ────────────────────────────────────────────────────────
    if (builder.Environment.IsDevelopment())
    {
        // Dev mode: accept "Bearer demo-{username}" tokens without Cognito
        builder.Services.AddAuthentication("Demo")
            .AddScheme<AuthenticationSchemeOptions, DemoAuthHandler>("Demo", _ => { });
    }
    else
    {
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = jwtAuthority;
                options.Audience = jwtAudience;
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30)
                };
            });
    }

    builder.Services.AddAuthorization();

    // ── OpenTelemetry (X-Ray) ─────────────────────────────────────────────────
    builder.Services.AddOpenTelemetry()
        .ConfigureResource(r => r.AddService("order-service", serviceVersion: "1.0.0"))
        .WithTracing(tracing =>
        {
            tracing
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddOtlpExporter(otlp =>
                {
                    otlp.Endpoint = new Uri(builder.Configuration["Otlp:Endpoint"] ?? "http://localhost:4317");
                });
        });

    // ── Health Checks ─────────────────────────────────────────────────────────
    builder.Services.AddHealthChecks()
        .AddLivenessAndReadiness(postgresConnectionString: connectionString);

    // ── Swagger ───────────────────────────────────────────────────────────────
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen(c =>
    {
        c.SwaggerDoc("v1", new() { Title = "TrueMarket Order Service", Version = "v1" });
        c.AddSecurityDefinition("Bearer", new()
        {
            Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        });
    });

    // ─────────────────────────────────────────────────────────────────────────
    var app = builder.Build();

    // ── Middleware Pipeline ───────────────────────────────────────────────────
    app.UseCorrelationId();

    if (app.Environment.IsDevelopment())
    {
        app.UseSwagger();
        app.UseSwaggerUI();
    }

    app.UseAuthentication();
    app.UseAuthorization();

    // ── Endpoints ─────────────────────────────────────────────────────────────
    app.MapOrderEndpoints();
    app.MapHealthEndpoints();

    // ── DB Schema on startup ──────────────────────────────────────────────────
    using (var scope = app.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var conn = db.Database.GetDbConnection();
        await conn.OpenAsync();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "CREATE SCHEMA IF NOT EXISTS orders";
            await cmd.ExecuteNonQueryAsync();
        }
        var creator = db.GetService<IRelationalDatabaseCreator>();
        using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema='orders' AND table_name='orders')";
            var exists = (bool)(await cmd.ExecuteScalarAsync())!;
            if (!exists)
                await creator.CreateTablesAsync();
        }
        await conn.CloseAsync();
    }

    // ── Kafka topic pre-creation ──────────────────────────────────────────────
    // Ensures all topics exist before the Kafka rider subscribes.
    // Without this, the rider faults on startup if a topic hasn't been produced to yet.
    var allTopics = new[]
    {
        "order.placed", "order.confirmed", "order.cancelled",
        "payment.succeeded", "payment.failed",
        "shipment.created", "shipment.shipped", "shipment.delivered",
    };
    try
    {
        using var adminClient = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = kafkaBootstrapServers }).Build();
        var specs = allTopics.Select(t => new TopicSpecification { Name = t, NumPartitions = 3, ReplicationFactor = 1 }).ToList();
        await adminClient.CreateTopicsAsync(specs);
        Log.Information("Kafka topics ensured: {Topics}", string.Join(", ", allTopics));
    }
    catch (CreateTopicsException ex)
    {
        var failures = ex.Results.Where(r => r.Error.Code != ErrorCode.TopicAlreadyExists);
        if (failures.Any())
            Log.Warning("Some Kafka topics could not be created: {Errors}", string.Join(", ", failures.Select(r => $"{r.Topic}: {r.Error.Reason}")));
    }

    Log.Information("Order Service starting on {Environment}", app.Environment.EnvironmentName);
    await app.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Order Service failed to start");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
