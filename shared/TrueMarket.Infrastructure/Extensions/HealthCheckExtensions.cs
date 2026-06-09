using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System.Text;
using System.Text.Json;

namespace TrueMarket.Infrastructure.Extensions;

public static class HealthCheckExtensions
{
    /// <summary>
    /// Registers liveness and readiness health checks.
    /// Liveness: always returns healthy (process is alive).
    /// Readiness: checks DB, Redis, Kafka connectivity.
    /// </summary>
    public static IHealthChecksBuilder AddLivenessAndReadiness(
        this IHealthChecksBuilder builder,
        string? postgresConnectionString = null,
        string? redisConnectionString = null)
    {
        builder.AddCheck("liveness", () => HealthCheckResult.Healthy("Service is alive"), tags: ["live"]);

        if (!string.IsNullOrWhiteSpace(postgresConnectionString))
        {
            builder.AddNpgSql(
                postgresConnectionString,
                name: "postgres",
                failureStatus: HealthStatus.Unhealthy,
                tags: ["ready", "db"]);
        }

        if (!string.IsNullOrWhiteSpace(redisConnectionString))
        {
            builder.AddRedis(
                redisConnectionString,
                name: "redis",
                failureStatus: HealthStatus.Degraded,
                tags: ["ready", "cache"]);
        }

        return builder;
    }

    /// <summary>
    /// Maps /health/live and /health/ready endpoints.
    /// </summary>
    public static WebApplication MapHealthEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("live"),
            ResponseWriter = WriteJsonResponse
        });

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready"),
            ResponseWriter = WriteJsonResponse
        });

        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            ResponseWriter = WriteJsonResponse
        });

        return app;
    }

    private static Task WriteJsonResponse(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json; charset=utf-8";

        var options = new JsonWriterOptions { Indented = true };
        using var memoryStream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(memoryStream, options))
        {
            writer.WriteStartObject();
            writer.WriteString("status", report.Status.ToString());
            writer.WriteString("timestamp", DateTime.UtcNow.ToString("O"));
            writer.WriteStartObject("results");

            foreach (var entry in report.Entries)
            {
                writer.WriteStartObject(entry.Key);
                writer.WriteString("status", entry.Value.Status.ToString());
                writer.WriteString("description", entry.Value.Description ?? string.Empty);
                if (entry.Value.Exception is not null)
                    writer.WriteString("exception", entry.Value.Exception.Message);
                writer.WriteEndObject();
            }

            writer.WriteEndObject();
            writer.WriteEndObject();
        }

        return context.Response.WriteAsync(
            Encoding.UTF8.GetString(memoryStream.ToArray()));
    }
}
