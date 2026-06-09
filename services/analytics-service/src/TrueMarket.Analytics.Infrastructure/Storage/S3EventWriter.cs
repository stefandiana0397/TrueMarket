using Amazon;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace TrueMarket.Analytics.Infrastructure.Storage;

public interface IEventWriter
{
    Task WriteEventAsync<T>(T evt, string eventType, CancellationToken ct = default) where T : class;
}

public sealed class S3EventWriter : IEventWriter
{
    private readonly IAmazonS3 _s3;
    private readonly string _bucketName;
    private readonly ILogger<S3EventWriter> _logger;

    public S3EventWriter(IConfiguration config, ILogger<S3EventWriter> logger)
    {
        _logger = logger;
        _bucketName = config["S3:BucketName"] ?? "truemarketplace-events";

        var region = config["AWS:Region"] ?? "us-east-1";
        var serviceUrl = config["AWS:ServiceURL"];

        var awsConfig = new AmazonS3Config
        {
            RegionEndpoint = RegionEndpoint.GetBySystemName(region)
        };

        if (!string.IsNullOrWhiteSpace(serviceUrl))
        {
            awsConfig.ServiceURL = serviceUrl;
            awsConfig.ForcePathStyle = true; // Required for LocalStack
        }

        _s3 = new AmazonS3Client(awsConfig);
    }

    public async Task WriteEventAsync<T>(T evt, string eventType, CancellationToken ct = default)
        where T : class
    {
        var now = DateTime.UtcNow;

        // Partition by event type / year / month / day for efficient Athena queries
        var key = $"events/{eventType}/{now:yyyy}/{now:MM}/{now:dd}/{now:HH}/{Guid.NewGuid():N}.json";

        var envelope = new
        {
            eventType,
            timestamp = now.ToString("O"),
            payload = evt
        };

        var json = JsonSerializer.Serialize(envelope, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        });

        try
        {
            var request = new PutObjectRequest
            {
                BucketName = _bucketName,
                Key = key,
                ContentType = "application/json",
                ContentBody = json,
                ServerSideEncryptionMethod = ServerSideEncryptionMethod.AES256
            };

            await _s3.PutObjectAsync(request, ct);
            _logger.LogDebug("Written {EventType} event to s3://{Bucket}/{Key}", eventType, _bucketName, key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write {EventType} event to S3", eventType);
            throw;
        }
    }

    public async Task EnsureBucketExistsAsync(CancellationToken ct = default)
    {
        try
        {
            await _s3.EnsureBucketExistsAsync(_bucketName);
            _logger.LogInformation("S3 bucket {Bucket} is ready", _bucketName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not ensure S3 bucket {Bucket} exists", _bucketName);
        }
    }
}
