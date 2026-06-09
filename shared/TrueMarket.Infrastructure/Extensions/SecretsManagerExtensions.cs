using Amazon;
using Amazon.SecretsManager;
using Amazon.SecretsManager.Model;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace TrueMarket.Infrastructure.Extensions;

public static class SecretsManagerExtensions
{
    /// <summary>
    /// Fetches a JSON secret from AWS Secrets Manager and returns the specified key value.
    /// If running locally (no SecretArn configured), falls back to the provided default.
    /// </summary>
    public static async Task<string> GetSecretValueAsync(
        string secretArn,
        string jsonKey,
        string fallback,
        string region = "us-east-1",
        string? serviceUrl = null)
    {
        if (string.IsNullOrWhiteSpace(secretArn))
            return fallback;

        try
        {
            var config = new AmazonSecretsManagerConfig { RegionEndpoint = RegionEndpoint.GetBySystemName(region) };
            if (!string.IsNullOrWhiteSpace(serviceUrl))
                config.ServiceURL = serviceUrl;

            using var client = new AmazonSecretsManagerClient(config);
            var request = new GetSecretValueRequest { SecretId = secretArn };
            var response = await client.GetSecretValueAsync(request);

            var secret = response.SecretString ?? string.Empty;
            var doc = JsonDocument.Parse(secret);

            return doc.RootElement.TryGetProperty(jsonKey, out var element)
                ? element.GetString() ?? fallback
                : fallback;
        }
        catch (Exception)
        {
            return fallback;
        }
    }

    /// <summary>
    /// Builds a PostgreSQL connection string by fetching credentials from Secrets Manager.
    /// Secret should be JSON with keys: host, port, dbname, username, password.
    /// </summary>
    public static async Task<string> GetPostgresConnectionStringAsync(
        string secretArn,
        string region = "us-east-1",
        string? serviceUrl = null)
    {
        if (string.IsNullOrWhiteSpace(secretArn))
            throw new InvalidOperationException("SecretArn must be provided to fetch PostgreSQL credentials.");

        var config = new AmazonSecretsManagerConfig { RegionEndpoint = RegionEndpoint.GetBySystemName(region) };
        if (!string.IsNullOrWhiteSpace(serviceUrl))
            config.ServiceURL = serviceUrl;

        using var client = new AmazonSecretsManagerClient(config);
        var request = new GetSecretValueRequest { SecretId = secretArn };
        var response = await client.GetSecretValueAsync(request);

        using var doc = JsonDocument.Parse(response.SecretString!);
        var root = doc.RootElement;

        var host = root.GetProperty("host").GetString()!;
        var port = root.TryGetProperty("port", out var p) ? p.GetInt32() : 5432;
        var dbname = root.GetProperty("dbname").GetString()!;
        var username = root.GetProperty("username").GetString()!;
        var password = root.GetProperty("password").GetString()!;

        return $"Host={host};Port={port};Database={dbname};Username={username};Password={password};SSL Mode=Require;Trust Server Certificate=true;";
    }

    /// <summary>
    /// Adds secrets manager values to the IConfigurationBuilder as a flat key-value source.
    /// </summary>
    public static IConfigurationBuilder AddSecretsManager(
        this IConfigurationBuilder builder,
        string secretArn,
        string region = "us-east-1",
        string? serviceUrl = null)
    {
        if (string.IsNullOrWhiteSpace(secretArn))
            return builder;

        var config = new AmazonSecretsManagerConfig { RegionEndpoint = RegionEndpoint.GetBySystemName(region) };
        if (!string.IsNullOrWhiteSpace(serviceUrl))
            config.ServiceURL = serviceUrl;

        using var client = new AmazonSecretsManagerClient(config);
        var request = new GetSecretValueRequest { SecretId = secretArn };

        try
        {
            var response = client.GetSecretValueAsync(request).GetAwaiter().GetResult();
            using var doc = JsonDocument.Parse(response.SecretString!);

            var dict = doc.RootElement.EnumerateObject()
                .ToDictionary(p => p.Name, p => p.Value.GetString() ?? string.Empty);

            builder.AddInMemoryCollection(dict!);
        }
        catch
        {
            // If secret not found (e.g. local dev), silently continue
        }

        return builder;
    }
}
