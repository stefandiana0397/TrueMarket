using MassTransit;
using Serilog;
using TrueMarket.Analytics.Api.Endpoints;
using TrueMarket.Analytics.Infrastructure.Messaging.Consumers;
using TrueMarket.Analytics.Infrastructure.Storage;
using TrueMarket.Contracts.Events;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

var kafkaBootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:9092";

builder.Services.AddSingleton<IEventWriter, S3EventWriter>();

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderPlacedAnalyticsConsumer>();
    x.AddConsumer<PaymentSucceededAnalyticsConsumer>();
    x.AddConsumer<OrderCancelledAnalyticsConsumer>();
    x.AddConsumer<ShipmentCreatedAnalyticsConsumer>();
    x.UsingInMemory();

    x.AddRider(rider =>
    {
        rider.AddConsumer<OrderPlacedAnalyticsConsumer>();
        rider.AddConsumer<PaymentSucceededAnalyticsConsumer>();
        rider.AddConsumer<OrderCancelledAnalyticsConsumer>();
        rider.AddConsumer<ShipmentCreatedAnalyticsConsumer>();

        rider.UsingKafka((ctx, k) =>
        {
            k.Host(kafkaBootstrapServers);

            k.TopicEndpoint<OrderPlacedEvent>("order.placed", "analytics-service", e =>
                e.ConfigureConsumer<OrderPlacedAnalyticsConsumer>(ctx));
            k.TopicEndpoint<PaymentSucceededEvent>("payment.succeeded", "analytics-service", e =>
                e.ConfigureConsumer<PaymentSucceededAnalyticsConsumer>(ctx));
            k.TopicEndpoint<OrderCancelledEvent>("order.cancelled", "analytics-service", e =>
                e.ConfigureConsumer<OrderCancelledAnalyticsConsumer>(ctx));
            k.TopicEndpoint<ShipmentCreatedEvent>("shipment.created", "analytics-service", e =>
                e.ConfigureConsumer<ShipmentCreatedAnalyticsConsumer>(ctx));
        });
    });
});

builder.Services.AddAuthentication().AddJwtBearer(opt =>
    opt.Authority = builder.Configuration["Jwt:Authority"]);
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseAuthentication();
app.UseAuthorization();
app.MapDashboardEndpoints();
app.MapHealthChecks("/health/live");

// Ensure S3 bucket exists
var writer = app.Services.GetRequiredService<IEventWriter>();
if (writer is S3EventWriter s3Writer)
    await s3Writer.EnsureBucketExistsAsync();

await app.RunAsync();
