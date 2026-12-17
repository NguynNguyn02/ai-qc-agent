using MassTransit;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using AiQc.Core.Configuration;

namespace AiQc.Infrastructure.MassTransit;

public static class MassTransitExtensions
{
    /// <summary>
    /// Đăng ký MassTransit + RabbitMQ. Chỉ bật khi RabbitConfig:RabbitEnabled = true.
    /// Thêm consumer mới: x.AddConsumer&lt;YourConsumer&gt;() và cfg.ReceiveEndpoint("queue-name", ...).
    /// </summary>
    public static IServiceCollection AddRabbitMQ(this IServiceCollection services, IConfiguration configuration)
    {
        var queueSettings = configuration.GetSection("RabbitConfig").Get<RabbitConfig>();
        if (queueSettings is null || !queueSettings.RabbitEnabled)
            return services;

        services.AddMassTransit(x =>
        {
            if (queueSettings.ConsumerEnabled)
            {
                // Ví dụ: x.AddConsumer<ScoreNotificationConsumer>();
            }

            x.UsingRabbitMq((context, cfg) =>
            {
                cfg.Host(queueSettings.RabbitHostName, queueSettings.RabbitPort, queueSettings.RabbitVirtualHost, h =>
                {
                    h.Username(queueSettings.RabbitUsername);
                    h.Password(queueSettings.RabbitPassword);
                });

                if (queueSettings.ConsumerEnabled)
                {
                    // Ví dụ:
                    // cfg.ReceiveEndpoint("sample-notification", e =>
                    // {
                    //     e.ConfigureConsumer<ScoreNotificationConsumer>(context);
                    //     e.UseMessageRetry(r => r.Incremental(3, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5)));
                    // });
                }
            });
        });

        services.AddSingleton<IPublishEndpoint>(provider => provider.GetRequiredService<IBus>());

        if (queueSettings.PublisherEnabled)
        {
            // Ví dụ: EndpointConvention.Map<SampleQueueEvent>(queueSettings.BuildEndPoint("sample-notification"));
        }

        return services;
    }

    public static IApplicationBuilder UseRabbitMQ(this IApplicationBuilder app, IHostApplicationLifetime lifetime)
    {
        return app;
    }
}
