using AiQc.Infrastructure.RedisCache.Interfaces;
using AiQc.Infrastructure.RedisCache.Implements;

namespace AiQc.Infrastructure.RedisCache.Implements;

public class RedisStorage<TRedisConfig> : RedisStorage, IRedisStorage<TRedisConfig>
    where TRedisConfig : IRedisConfig
{

    public RedisStorage(RedisConnection<TRedisConfig> redisConnection)
        : base(redisConnection.WriteConnection, redisConnection.ReadConnection)
    {
        Config = redisConnection.RedisConfig;
    }

    public TRedisConfig Config { get; set; }
}
