using AiQc.Infrastructure.RedisCache.Interfaces;

namespace AiQc.Infrastructure.RedisCache.Interfaces;

public interface IRedisConfig
{
    string Server { get; set; }
    string Password { get; set; }
    string Prefix { get; set; }
    int DbId { get; set; }
    int LogDbId { get; set; }
}

public interface IRedisStorage<RedisConfig> : IRedisStorage
    where RedisConfig : IRedisConfig
{
    RedisConfig Config { get; set; }
}
