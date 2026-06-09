using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using Serilog;
using TrueMarket.Contracts.Events;
using TrueMarket.Payment.Api.Endpoints;
using TrueMarket.Payment.Api.Webhooks;
using TrueMarket.Payment.Application.Commands;
using TrueMarket.Payment.Infrastructure.Dev;
using TrueMarket.Payment.Infrastructure.Messaging.Consumers;
using TrueMarket.Payment.Infrastructure.Persistence;
using TrueMarket.Payment.Infrastructure.Stripe;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var kafkaBootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:9092";

builder.Services.Configure<StripeOptions>(builder.Configuration.GetSection("Stripe"));
builder.Services.AddDbContext<PaymentDbContext>(opt =>
    opt.UseNpgsql(connectionString, npg => npg.EnableRetryOnFailure(3)));

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(ProcessPaymentCommand).Assembly));

builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
if (builder.Environment.IsDevelopment())
    builder.Services.AddScoped<IPaymentGateway, DevPaymentGateway>();
else
    builder.Services.AddScoped<IPaymentGateway, StripePaymentGateway>();
builder.Services.AddScoped<IPaymentEventPublisher, MassTransitPaymentPublisher>();

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderPlacedConsumer>();
    x.UsingInMemory();

    x.AddRider(rider =>
    {
        rider.AddConsumer<OrderPlacedConsumer>();
        rider.AddProducer<PaymentSucceededEvent>("payment.succeeded");
        rider.AddProducer<PaymentFailedEvent>("payment.failed");

        rider.UsingKafka((ctx, k) =>
        {
            k.Host(kafkaBootstrapServers);
            k.TopicEndpoint<OrderPlacedEvent>("order.placed", "payment-service", e =>
            {
                e.ConfigureConsumer<OrderPlacedConsumer>(ctx);
            });
        });
    });
});

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt => opt.Authority = builder.Configuration["Jwt:Authority"]);
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseAuthentication();
app.UseAuthorization();
app.MapPaymentEndpoints();
app.MapStripeWebhook();
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    var conn = db.Database.GetDbConnection();
    await conn.OpenAsync();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "CREATE SCHEMA IF NOT EXISTS payments";
        await cmd.ExecuteNonQueryAsync();
    }
    var creator = db.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema='payments' AND table_name='payments')";
        var exists = (bool)(await cmd.ExecuteScalarAsync())!;
        if (!exists) await creator.CreateTablesAsync();
    }
    await conn.CloseAsync();
}

await app.RunAsync();

public sealed class MassTransitPaymentPublisher : IPaymentEventPublisher
{
    private readonly IServiceProvider _sp;
    public MassTransitPaymentPublisher(IServiceProvider sp) => _sp = sp;
    public Task PublishAsync<T>(T evt, string topic, CancellationToken ct = default) where T : class
        => _sp.GetRequiredService<MassTransit.ITopicProducer<T>>().Produce(evt, ct);
}
