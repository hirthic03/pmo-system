using Microsoft.Extensions.Caching.Memory;
using PMO.Application.Interfaces;
using StackExchange.Redis;
using System.Text.Json;

namespace PMO.Infrastructure.Services;

public class RedisCacheService : ICacheService
{
    private readonly IConnectionMultiplexer _redis;
    private readonly IDatabase _database;
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<RedisCacheService> _logger;

    public RedisCacheService(
        IConnectionMultiplexer redis,
        IMemoryCache memoryCache,
        ILogger<RedisCacheService> logger)
    {
        _redis = redis;
        _database = _redis.GetDatabase();
        _memoryCache = memoryCache;
        _logger = logger;
    }

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            // Try memory cache first
            if (_memoryCache.TryGetValue(key, out T? cachedValue))
            {
                _logger.LogDebug("Cache hit (memory) for key: {Key}", key);
                return cachedValue;
            }

            // Try Redis
            var value = await _database.StringGetAsync(key);
            if (value.HasValue)
            {
                _logger.LogDebug("Cache hit (Redis) for key: {Key}", key);
                var deserializedValue = JsonSerializer.Deserialize<T>(value!);
                
                // Store in memory cache for faster subsequent access
                _memoryCache.Set(key, deserializedValue, TimeSpan.FromMinutes(1));
                
                return deserializedValue;
            }

            _logger.LogDebug("Cache miss for key: {Key}", key);
            return default;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving cache for key: {Key}", key);
            return default;
        }
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? expiry = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(value);
            var redisExpiry = expiry ?? TimeSpan.FromMinutes(5);
            
            await _database.StringSetAsync(key, json, redisExpiry);
            
            // Also set in memory cache
            _memoryCache.Set(key, value, TimeSpan.FromMinutes(1));
            
            _logger.LogDebug("Cache set for key: {Key} with expiry: {Expiry}", key, redisExpiry);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error setting cache for key: {Key}", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            await _database.KeyDeleteAsync(key);
            _memoryCache.Remove(key);
            
            _logger.LogDebug("Cache removed for key: {Key}", key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing cache for key: {Key}", key);
        }
    }

    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_memoryCache.TryGetValue(key, out _))
                return true;
                
            return await _database.KeyExistsAsync(key);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking cache existence for key: {Key}", key);
            return false;
        }
    }

    public async Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        try
        {
            var endpoints = _redis.GetEndPoints();
            var server = _redis.GetServer(endpoints.First());
            
            var keys = server.Keys(pattern: pattern).ToArray();
            if (keys.Any())
            {
                await _database.KeyDeleteAsync(keys);
                _logger.LogDebug("Removed {Count} keys matching pattern: {Pattern}", keys.Length, pattern);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error removing cache by pattern: {Pattern}", pattern);
        }
    }
}