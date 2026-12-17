using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using AiQc.Core.Configuration;
using AiQc.Core.Idempotent.IdempotentAPI.DistributedAccessLock.Abstractions;

namespace AiQc.Core.Idempotent.IdempotentAPI.Cache.Redis;

public static class ConfigureServices
{
    public static IServiceCollection AddIdempotentRedisCache(this IServiceCollection services, IConfiguration configuration)
    {
        var cacheProvider = configuration.GetSection("Redis").Get<RedisConfig>();
        //var asyncPolicy = PollyExtensions.CreateDefaultPolicy(cfg =>
        //{
        //    cfg.Or<RedisServerException>()
        //        .Or<RedisConnectionException>();
        //});

        var redisConnectConfig = new ConfigurationOptions
        {
            EndPoints = { cacheProvider?.Server! },
            Password = cacheProvider?.Password,
            DefaultDatabase = cacheProvider?.DbId
        };
        services.AddSingleton<IIdempotencyCache>(s => new IdempotencyRedisCache(redisConnectConfig, cacheProvider?.Prefix!));

        return services;
    }
}
