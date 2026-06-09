using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using StackExchange.Redis;
using TrueMarket.Contracts.Events;
using TrueMarket.Inventory.Api.Endpoints;
using TrueMarket.Inventory.Application.Commands;
using TrueMarket.Inventory.Infrastructure.Locking;
using TrueMarket.Inventory.Infrastructure.Messaging.Consumers;
using TrueMarket.Inventory.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .WriteTo.Console());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var redisConnStr = builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
var kafkaBootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:9092";

// EF Core
builder.Services.AddDbContext<InventoryDbContext>(opt =>
    opt.UseNpgsql(connectionString, npg => npg.EnableRetryOnFailure(3)));
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();

// Redis
builder.Services.AddSingleton<IConnectionMultiplexer>(
    ConnectionMultiplexer.Connect(redisConnStr));
builder.Services.AddSingleton<RedisInventoryLock>();
builder.Services.AddSingleton<IInventoryLock>(sp => sp.GetRequiredService<RedisInventoryLock>());

// MediatR
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(ReserveStockCommand).Assembly));

// MassTransit + Kafka
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderPlacedConsumer>();
    x.AddConsumer<PaymentFailedConsumer>();
    x.UsingInMemory();

    x.AddRider(rider =>
    {
        rider.AddConsumer<OrderPlacedConsumer>();
        rider.AddConsumer<PaymentFailedConsumer>();
        rider.AddProducer<InventoryReservedEvent>("inventory.reserved");
        rider.AddProducer<InventoryReleasedEvent>("inventory.released");
        rider.AddProducer<StockDepletedEvent>("inventory.depleted");

        rider.UsingKafka((ctx, k) =>
        {
            k.Host(kafkaBootstrapServers);
            k.TopicEndpoint<OrderPlacedEvent>("order.placed", "inventory-service", e =>
            {
                e.ConfigureConsumer<OrderPlacedConsumer>(ctx);
                e.UseMessageRetry(r => r.Exponential(5, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2)));
            });
            k.TopicEndpoint<PaymentFailedEvent>("payment.failed", "inventory-service", e =>
            {
                e.ConfigureConsumer<PaymentFailedConsumer>(ctx);
            });
        });
    });
});

// Register IInventoryEventPublisher as MassTransit IPublishEndpoint wrapper
builder.Services.AddScoped<IInventoryEventPublisher, MassTransitInventoryPublisher>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.Authority = builder.Configuration["Jwt:Authority"];
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseAuthentication();
app.UseAuthorization();
app.MapInventoryEndpoints();
app.MapHealthChecks("/health/live");
app.MapHealthChecks("/health/ready");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    var conn = db.Database.GetDbConnection();
    await conn.OpenAsync();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "CREATE SCHEMA IF NOT EXISTS inventory";
        await cmd.ExecuteNonQueryAsync();
    }
    var creator = db.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema='inventory' AND table_name='inventory_items')";
        var exists = (bool)(await cmd.ExecuteScalarAsync())!;
        if (!exists) await creator.CreateTablesAsync();
    }
    await conn.CloseAsync();
}

// ── Dev stock seeding ─────────────────────────────────────────────────────────
// Seeds Redis inventory counters for known dev products if they don't exist yet.
if (app.Environment.IsDevelopment())
{
    var redisLock = app.Services.GetRequiredService<RedisInventoryLock>();
    var devProducts = new[]
    {
        Guid.Parse("11111111-1111-1111-1111-111111111101"),
        Guid.Parse("11111111-1111-1111-1111-111111111102"),
        Guid.Parse("11111111-1111-1111-1111-111111111103"),
        Guid.Parse("11111111-1111-1111-1111-111111111104"),
        Guid.Parse("22222222-2222-2222-2222-222222222201"),
        Guid.Parse("22222222-2222-2222-2222-222222222202"),
        Guid.Parse("22222222-2222-2222-2222-222222222203"),
        Guid.Parse("22222222-2222-2222-2222-222222222204"),
        Guid.Parse("33333333-3333-3333-3333-333333333301"),
        Guid.Parse("33333333-3333-3333-3333-333333333302"),
        Guid.Parse("33333333-3333-3333-3333-333333333303"),
        Guid.Parse("33333333-3333-3333-3333-333333333304"),
    };
    var redis = app.Services.GetRequiredService<IConnectionMultiplexer>().GetDatabase();
    foreach (var productId in devProducts)
    {
        var key = $"inventory:stock:{productId}";
        // NX = only set if not already present, so restarts don't reset depleted stock
        await redis.StringSetAsync(key, 100, when: When.NotExists);
    }
}

await app.RunAsync();

// ── Local MassTransit event publisher ─────────────────────────────────────────
public sealed class MassTransitInventoryPublisher : IInventoryEventPublisher
{
    private readonly IServiceProvider _sp;
    public MassTransitInventoryPublisher(IServiceProvider sp) => _sp = sp;
    public Task PublishAsync<T>(T evt, string topic, CancellationToken ct = default) where T : class
        => _sp.GetRequiredService<MassTransit.ITopicProducer<T>>().Produce(evt, ct);
}
