using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Serilog;
using TrueMarket.Contracts.Events;
using TrueMarket.Fulfillment.Api.Endpoints;
using TrueMarket.Fulfillment.Application.Commands;
using TrueMarket.Fulfillment.Infrastructure.Carriers;
using TrueMarket.Fulfillment.Infrastructure.Dev;
using TrueMarket.Fulfillment.Infrastructure.Messaging.Consumers;
using TrueMarket.Fulfillment.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg.ReadFrom.Configuration(ctx.Configuration).WriteTo.Console());

var kafkaBootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:9092";
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;

builder.Services.AddDbContext<FulfillmentDbContext>(opt =>
    opt.UseNpgsql(connectionString, npg => npg.EnableRetryOnFailure(3)));

builder.Services.AddScoped<IShipmentRepository, ShipmentRepository>();
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<ICarrierClient, DevCarrierClient>();
    builder.Services.AddHostedService<DevShipmentProgressService>();
}
else
{
    builder.Services.AddHttpClient<UpsCarrierClient>();
    builder.Services.AddScoped<ICarrierClient, UpsCarrierClient>();
}
builder.Services.AddScoped<IFulfillmentEventPublisher, MassTransitFulfillmentPublisher>();

builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(CreateShipmentCommand).Assembly));

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderConfirmedConsumer>();
    x.UsingInMemory();

    x.AddRider(rider =>
    {
        rider.AddConsumer<OrderConfirmedConsumer>();
        rider.AddProducer<ShipmentCreatedEvent>("shipment.created");
        rider.AddProducer<ShipmentShippedEvent>("shipment.shipped");
        rider.AddProducer<ShipmentDeliveredEvent>("shipment.delivered");

        rider.UsingKafka((ctx, k) =>
        {
            k.Host(kafkaBootstrapServers);
            k.TopicEndpoint<OrderConfirmedEvent>("order.confirmed", "fulfillment-service", e =>
            {
                e.ConfigureConsumer<OrderConfirmedConsumer>(ctx);
                e.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(10)));
            });
        });
    });
});

builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.MapShipmentEndpoints();
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FulfillmentDbContext>();
    var conn = db.Database.GetDbConnection();
    await conn.OpenAsync();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "CREATE SCHEMA IF NOT EXISTS fulfillment";
        await cmd.ExecuteNonQueryAsync();
    }
    var creator = db.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema='fulfillment' AND table_name='shipments')";
        var exists = (bool)(await cmd.ExecuteScalarAsync())!;
        if (!exists) await creator.CreateTablesAsync();
    }
    await conn.CloseAsync();
}

await app.RunAsync();

public sealed class MassTransitFulfillmentPublisher : IFulfillmentEventPublisher
{
    private readonly IServiceProvider _serviceProvider;
    public MassTransitFulfillmentPublisher(IServiceProvider serviceProvider) => _serviceProvider = serviceProvider;
    public Task PublishAsync<T>(T evt, string topic, CancellationToken ct = default) where T : class
    {
        var producer = _serviceProvider.GetRequiredService<MassTransit.ITopicProducer<T>>();
        return producer.Produce(evt, ct);
    }
}
