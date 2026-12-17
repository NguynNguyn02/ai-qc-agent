using StackExchange.Redis;
using AiQc.Core.Idempotent.IdempotentAPI.DistributedAccessLock.Abstractions;
namespace AiQc.Core.Idempotent.IdempotentAPI.Cache.Redis;

public class IdempotencyRedisCache : IIdempotencyCache
{
    private readonly IDatabase _cache;
    private readonly string _instance;
    private double _expiresInMilliseconds;

    public IdempotencyRedisCache(ConfigurationOptions configurationOptions, string prefix)
    {
        var connection = ConnectionMultiplexer.Connect(configurationOptions);
        _cache = connection.GetDatabase(configurationOptions.DefaultDatabase.GetValueOrDefault());
        _instance = prefix;
    }

    public object CreateCacheEntryOptions(double expiresInMilliseconds)
    {
        _expiresInMilliseconds = expiresInMilliseconds;
        return null;
    }

    public object CreateCacheEntryOptions(int expireHours)
    {
        _expiresInMilliseconds = 3600000 * expireHours;
        return null;
    }

    public async Task<byte[]> GetOrDefault(string key, byte[] defaultValue, object? options = null, CancellationToken token = default)
    {
        if (key is null)
        {
            throw new ArgumentNullException(nameof(key));
        }
        byte[] cachedData = _cache.StringGet(GetKeyForRedis(key));
        return cachedData is null ? defaultValue : cachedData;
    }

    public async Task<byte[]> GetOrSet(string key, byte[] defaultValue, object? options = null, CancellationToken token = default)
    {
        if (key is null)
        {
            throw new ArgumentNullException(nameof(key));
        }

        byte[] cachedData = _cache.StringGet(GetKeyForRedis(key));

        if (cachedData is null)
        {
            _cache.StringSet(GetKeyForRedis(key), defaultValue, TimeSpan.FromMilliseconds(_expiresInMilliseconds));
            return defaultValue;
        }

        return cachedData;
    }

    public async Task Remove(string key, CancellationToken token = default)
    {
        if (key is null)
        {
            throw new ArgumentNullException(nameof(key));
        }

        _cache.KeyDelete(GetKeyForRedis(key));
    }

    public async Task Set(string key, byte[] value, object? options = null, CancellationToken token = default)
    {
        if (key is null)
        {
            throw new ArgumentNullException(nameof(key));
        }

        _cache.StringSet(GetKeyForRedis(key), value, TimeSpan.FromMilliseconds(_expiresInMilliseconds));
    }

    private string GetKeyForRedis(string key) => $"{_instance}{key}";


}
