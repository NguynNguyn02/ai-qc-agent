using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RedLockNet.SERedis;
using RedLockNet.SERedis.Configuration;
using StackExchange.Redis;
using AiQc.Core.Configuration;

namespace AiQc.Core.DistributedLock;

public static class RedLockConfigureServices
{
    public static IServiceCollection AddRedLock(this IServiceCollection services, IConfiguration configuration)
    {
        var redisConfig = configuration.GetSection("Redis")?.Get<RedisConfig>();

        var redisConnectConfig = new ConfigurationOptions
        {
            EndPoints = { redisConfig?.Server! },
            Password = redisConfig?.Password,
            DefaultDatabase = redisConfig?.DbId,
        };

        services.AddSingleton(sp =>
        {
            var multiplexers = new List<RedLockMultiplexer>
            {
                ConnectionMultiplexer.Connect(redisConnectConfig)
            };

            return RedLockFactory.Create(multiplexers);
        });


        services.AddSingleton<IDistributedLockProvider, RedLockProvider>();


        return services;
    }
}
