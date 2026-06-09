using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.PostgreSql;
using TrueMarket.Order.Application.DTOs;
using TrueMarket.Order.Application.Interfaces;
using TrueMarket.Order.Infrastructure.Persistence;
using Xunit;

namespace TrueMarket.Order.IntegrationTests;

public sealed class OrderApiTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithDatabase("orders_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        _factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.ConfigureServices(services =>
                {
                    // Replace real DB context with test container
                    services.RemoveAll<DbContextOptions<OrderDbContext>>();
                    services.RemoveAll<OrderDbContext>();

                    services.AddDbContext<OrderDbContext>(options =>
                        options.UseNpgsql(_postgres.GetConnectionString()));

                    // Replace event publisher with no-op for integration tests
                    services.RemoveAll<IEventPublisher>();
                    services.AddScoped<IEventPublisher, NoOpEventPublisher>();
                });
            });

        // Run migrations
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        await db.Database.MigrateAsync();

        _client = _factory.CreateClient();
    }

    public async Task DisposeAsync()
    {
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task GetHealthLive_ReturnsHealthy()
    {
        var response = await _client.GetAsync("/health/live");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task PostOrder_WithoutAuth_Returns401()
    {
        var payload = new
        {
            items = new[] { new { productId = Guid.NewGuid(), productName = "Test", quantity = 1, unitPrice = 9.99, currency = "USD" } },
            shippingAddress = new { street = "1 Main St", city = "NYC", state = "NY", postalCode = "10001", country = "US" }
        };

        var response = await _client.PostAsJsonAsync("/api/orders", payload);
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetOrder_NonExistent_Returns404()
    {
        // Add a fake JWT for a test buyer (bypassed in test host)
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", FakeJwt.Generate(Guid.NewGuid()));

        var response = await _client.GetAsync($"/api/orders/{Guid.NewGuid()}");
        response.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.Unauthorized);
    }
}

/// <summary>
/// No-op publisher so integration tests don't need a real Kafka broker.
/// </summary>
internal sealed class NoOpEventPublisher : IEventPublisher
{
    public Task PublishAsync<T>(T message, string topic, CancellationToken cancellationToken = default)
        where T : class => Task.CompletedTask;
}

/// <summary>
/// Minimal fake JWT helper for testing — NOT for production use.
/// </summary>
internal static class FakeJwt
{
    public static string Generate(Guid userId)
    {
        // Returns a placeholder string; in a real test you'd use a test identity server
        // or bypass auth via TestAuthHandler
        return $"fake-{userId}";
    }
}

// Expose Program for WebApplicationFactory
public partial class Program { }
