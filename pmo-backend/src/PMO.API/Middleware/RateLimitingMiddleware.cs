using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Memory;

namespace PMO.API.Middleware;

public class RateLimitingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly IMemoryCache _cache;
    private readonly ILogger<RateLimitingMiddleware> _logger;
    private readonly RateLimitOptions _options;
    
    public RateLimitingMiddleware(
        RequestDelegate next,
        IMemoryCache cache,
        ILogger<RateLimitingMiddleware> logger,
        IOptions<RateLimitOptions> options)
    {
        _next = next;
        _cache = cache;
        _logger = logger;
        _options = options.Value;
    }
    
    public async Task InvokeAsync(HttpContext context)
    {
        var endpoint = context.GetEndpoint();
        var rateLimitAttribute = endpoint?.Metadata.GetMetadata<RateLimitAttribute>();
        
        if (rateLimitAttribute == null)
        {
            await _next(context);
            return;
        }
        
        var key = GenerateClientKey(context);
        var limit = rateLimitAttribute.Limit ?? _options.DefaultLimit;
        var period = rateLimitAttribute.Period ?? _options.DefaultPeriod;
        
        var requestCount = await GetRequestCountAsync(key, period);
        
        if (requestCount >= limit)
        {
            _logger.LogWarning("Rate limit exceeded for client {ClientKey}", key);
            
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers.Add("X-RateLimit-Limit", limit.ToString());
            context.Response.Headers.Add("X-RateLimit-Remaining", "0");
            context.Response.Headers.Add("X-RateLimit-Reset", 
                DateTimeOffset.UtcNow.Add(period).ToUnixTimeSeconds().ToString());
            
            await context.Response.WriteAsync("Rate limit exceeded. Please try again later.");
            return;
        }
        
        await IncrementRequestCountAsync(key, period);
        
        context.Response.Headers.Add("X-RateLimit-Limit", limit.ToString());
        context.Response.Headers.Add("X-RateLimit-Remaining", 
            (limit - requestCount - 1).ToString());
        
        await _next(context);
    }
    
    private string GenerateClientKey(HttpContext context)
    {
        var userId = context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        
        if (!string.IsNullOrEmpty(userId))
        {
            return $"user_{userId}";
        }
        
        var ipAddress = context.Connection.RemoteIpAddress?.ToString();
        return $"ip_{ipAddress}";
    }
    
    private async Task<int> GetRequestCountAsync(string key, TimeSpan period)
    {
        var cacheKey = $"rate_limit_{key}";
        
        if (_cache.TryGetValue<RequestCounter>(cacheKey, out var counter))
        {
            return counter.Count;
        }
        
        return 0;
    }
    
    private async Task IncrementRequestCountAsync(string key, TimeSpan period)
    {
        var cacheKey = $"rate_limit_{key}";
        
        _cache.AddOrUpdate(cacheKey, 
            new RequestCounter { Count = 1, ResetTime = DateTimeOffset.UtcNow.Add(period) },
            (k, v) => 
            {
                v.Count++;
                return v;
            },
            new MemoryCacheEntryOptions
            {
                AbsoluteExpiration = DateTimeOffset.UtcNow.Add(period)
            });
    }
    
    private class RequestCounter
    {
        public int Count { get; set; }
        public DateTimeOffset ResetTime { get; set; }
    }
}

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class RateLimitAttribute : Attribute
{
    public int? Limit { get; set; }
    public TimeSpan? Period { get; set; }
}

public class RateLimitOptions
{
    public int DefaultLimit { get; set; } = 100;
    public TimeSpan DefaultPeriod { get; set; } = TimeSpan.FromMinutes(1);
    public bool EnableIpRateLimiting { get; set; } = true;
    public bool EnableUserRateLimiting { get; set; } = true;
}