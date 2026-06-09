using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.IdentityModel.Tokens;
using OpenSearch.Client;
using OpenSearch.Net;
using Serilog;
using Serilog.Events;
using TrueMarket.Catalog.Api.Endpoints;
using TrueMarket.Catalog.Application.Commands;
using TrueMarket.Catalog.Application.Interfaces;
using TrueMarket.Catalog.Infrastructure.Messaging.Consumers;
using TrueMarket.Catalog.Infrastructure.Persistence;
using TrueMarket.Catalog.Infrastructure.Search;
using TrueMarket.Infrastructure.Extensions;
using TrueMarket.Infrastructure.Middleware;

Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .WriteTo.Console()
    .CreateBootstrapLogger();

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((ctx, cfg) => cfg
    .ReadFrom.Configuration(ctx.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console());

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")!;
var kafkaBootstrapServers = builder.Configuration["Kafka:BootstrapServers"] ?? "localhost:9092";
var openSearchEndpoint = builder.Configuration["OpenSearch:Endpoint"] ?? "http://localhost:9200";

// EF Core
builder.Services.AddDbContext<CatalogDbContext>(opt =>
    opt.UseNpgsql(connectionString, npg => npg.EnableRetryOnFailure(3)));

// MediatR
builder.Services.AddMediatR(cfg =>
    cfg.RegisterServicesFromAssembly(typeof(CreateProductCommand).Assembly));

// OpenSearch
var node = new Uri(openSearchEndpoint);
var settings = new ConnectionSettings(node)
    .DefaultIndex("products");
var openSearchClient = new OpenSearchClient(settings);
builder.Services.AddSingleton<IOpenSearchClient>(openSearchClient);

// Application services
builder.Services.AddScoped<IProductRepository, TrueMarket.Catalog.Infrastructure.Persistence.ProductRepository>();
builder.Services.AddScoped<ISearchService, OpenSearchProductService>();

// MassTransit + Kafka
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<ProductCreatedIndexer>();
    x.UsingInMemory();

    x.AddRider(rider =>
    {
        rider.AddConsumer<ProductCreatedIndexer>();
        rider.UsingKafka((ctx, k) =>
        {
            k.Host(kafkaBootstrapServers);
            k.TopicEndpoint<ProductIndexRequest>("catalog.product-index", "catalog-service", e =>
            {
                e.ConfigureConsumer<ProductCreatedIndexer>(ctx);
                e.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(5)));
            });
        });
    });
});

// Auth
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opt =>
    {
        opt.Authority = builder.Configuration["Jwt:Authority"];
        opt.Audience = builder.Configuration["Jwt:Audience"] ?? "truemarketplace";
        opt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddHealthChecks().AddLivenessAndReadiness(postgresConnectionString: connectionString);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseCorrelationId();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseAuthentication();
app.UseAuthorization();
app.MapProductEndpoints();
app.MapHealthEndpoints();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    var conn = db.Database.GetDbConnection();
    await conn.OpenAsync();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "CREATE SCHEMA IF NOT EXISTS catalog";
        await cmd.ExecuteNonQueryAsync();
    }
    var creator = db.GetService<Microsoft.EntityFrameworkCore.Storage.IRelationalDatabaseCreator>();
    using (var cmd = conn.CreateCommand())
    {
        cmd.CommandText = "SELECT EXISTS(SELECT 1 FROM information_schema.tables WHERE table_schema='catalog' AND table_name='products')";
        var exists = (bool)(await cmd.ExecuteScalarAsync())!;
        if (!exists) await creator.CreateTablesAsync();
    }
    await conn.CloseAsync();
}

await app.RunAsync();
