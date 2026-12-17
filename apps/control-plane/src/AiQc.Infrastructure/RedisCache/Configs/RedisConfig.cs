using AiQc.Infrastructure.RedisCache.Interfaces;

namespace AiQc.Infrastructure.RedisCache.Configs;

public class RedisConfig : IRedisConfig
{
    public string Server { get; set; }
    public string Password { get; set; }
    public int DbId { get; set; }
    public int LogDbId { get; set; }
    public string Prefix { get; set; }
}
