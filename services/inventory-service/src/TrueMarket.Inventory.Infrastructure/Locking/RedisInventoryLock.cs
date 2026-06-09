using Microsoft.Extensions.Logging;
using StackExchange.Redis;
using TrueMarket.Inventory.Application.Commands;

namespace TrueMarket.Inventory.Infrastructure.Locking;

/// <summary>
/// Implements atomic stock reservation via a Redis Lua script.
/// The Lua script checks the available quantity and decrements in a single atomic operation,
/// preventing race conditions when multiple orders try to reserve the same stock simultaneously.
/// </summary>
public sealed class RedisInventoryLock : IInventoryLock
{
    private const string InventoryKeyPrefix = "inventory:stock:";

    /// <summary>
    /// Atomic Lua script: checks if available >= requested, then decrements.
    /// Returns 1 on success, 0 if insufficient stock.
    /// Keys[1] = stock key, ARGV[1] = quantity to reserve
    /// </summary>
    private static readonly string ReserveScript = @"
        local current = tonumber(redis.call('GET', KEYS[1]))
        if current == nil then
            return 0
        end
        local qty = tonumber(ARGV[1])
        if current < qty then
            return 0
        end
        redis.call('DECRBY', KEYS[1], qty)
        return 1
    ";

    private static readonly string ReleaseScript = @"
        redis.call('INCRBY', KEYS[1], ARGV[1])
        return 1
    ";

    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisInventoryLock> _logger;

    public RedisInventoryLock(IConnectionMultiplexer redis, ILogger<RedisInventoryLock> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public async Task<bool> TryAtomicReserveAsync(Guid productId, int quantity, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        var key = $"{InventoryKeyPrefix}{productId}";

        var result = await db.ScriptEvaluateAsync(
            ReserveScript,
            keys: [key],
            values: [(RedisValue)quantity]);

        var success = (int)result == 1;

        if (success)
            _logger.LogDebug("Reserved {Qty} units of product {ProductId} via Redis", quantity, productId);
        else
            _logger.LogDebug("Failed to reserve {Qty} units of product {ProductId} — insufficient stock", quantity, productId);

        return success;
    }

    public async Task ReleaseAsync(Guid productId, int quantity, CancellationToken ct = default)
    {
        var db = _redis.GetDatabase();
        var key = $"{InventoryKeyPrefix}{productId}";

        await db.ScriptEvaluateAsync(
            ReleaseScript,
            keys: [key],
            values: [(RedisValue)quantity]);

        _logger.LogDebug("Released {Qty} units of product {ProductId} in Redis", quantity, productId);
    }

    /// <summary>
    /// Initializes the Redis stock counter for a product.
    /// Should be called when a product's inventory is first set up or replenished.
    /// </summary>
    public async Task SetStockAsync(Guid productId, int quantity)
    {
        var db = _redis.GetDatabase();
        var key = $"{InventoryKeyPrefix}{productId}";
        await db.StringSetAsync(key, quantity);
        _logger.LogInformation("Set Redis stock for product {ProductId} to {Quantity}", productId, quantity);
    }
}
