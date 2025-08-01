using Microsoft.Extensions.Caching.Distributed;

namespace ProductCatalogApi.Services;

/// <summary>
/// デバッグ用のインメモリキャッシュ実装
/// </summary>
public class InMemoryDistributedCache : IDistributedCache
{
    private readonly Dictionary<string, CacheItem> _cache = new();
    private readonly object _lock = new();

    public byte[]? Get(string key)
    {
        lock (_lock)
        {
            if (_cache.TryGetValue(key, out var item) && !item.IsExpired)
            {
                return item.Value;
            }
            _cache.Remove(key);
            return null;
        }
    }

    public Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        return Task.FromResult(Get(key));
    }

    public void Refresh(string key)
    {
        // インメモリキャッシュでは何もしない
    }

    public Task RefreshAsync(string key, CancellationToken token = default)
    {
        return Task.CompletedTask;
    }

    public void Remove(string key)
    {
        lock (_lock)
        {
            _cache.Remove(key);
        }
    }

    public Task RemoveAsync(string key, CancellationToken token = default)
    {
        Remove(key);
        return Task.CompletedTask;
    }

    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        lock (_lock)
        {
            var expiration = CalculateExpiration(options);
            _cache[key] = new CacheItem(value, expiration);
        }
    }

    public Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        Set(key, value, options);
        return Task.CompletedTask;
    }

    private DateTime? CalculateExpiration(DistributedCacheEntryOptions options)
    {
        if (options.AbsoluteExpiration.HasValue)
            return options.AbsoluteExpiration.Value.DateTime;

        if (options.AbsoluteExpirationRelativeToNow.HasValue)
            return DateTime.UtcNow.Add(options.AbsoluteExpirationRelativeToNow.Value);

        if (options.SlidingExpiration.HasValue)
            return DateTime.UtcNow.Add(options.SlidingExpiration.Value);

        return null; // 無期限
    }

    private class CacheItem
    {
        public byte[] Value { get; }
        public DateTime? Expiration { get; }

        public CacheItem(byte[] value, DateTime? expiration)
        {
            Value = value;
            Expiration = expiration;
        }

        public bool IsExpired => Expiration.HasValue && DateTime.UtcNow > Expiration.Value;
    }
}
