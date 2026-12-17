using AiQc.Infrastructure.RedisCache.Configs;
using Flurl.Http.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using AiQc.Domain.Interfaces;
using AiQc.Domain.Interfaces.Qc;
using AiQc.Infrastructure.Ai;
using AiQc.Infrastructure.Qc;
using AiQc.Infrastructure.Repository.Qc;
using AiQc.Infrastructure.Consul;
using AiQc.Infrastructure.Context;
using AiQc.Infrastructure.EventSourcing;
using AiQc.Infrastructure.FileConfig;
using AiQc.Infrastructure.MassTransit;
using AiQc.Infrastructure.Repository;
using AiQc.Infrastructure.Repository.EventSourcing;
using AiQc.Core;
using AiQc.Core.Events;
using AiQc.Core.Mediator;

namespace AiQc.Infrastructure;

public class StartupApplication : IStartupApplication
{
    public int Priority => 2;
    public bool BeforeConfigure => true;

    public void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddHttpClient();

        // Consul service discovery: chỉ bật khi có ConsulOptions:ConsulAddress
        if (IsConsulEnabled(configuration))
            services.AddConsul(configuration);

        // Database chính
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        // Database lưu event (event sourcing)
        var eventConnectionString = configuration.GetConnectionString("EventStoreConnection");
        services.AddDbContext<EventStoreSqlContext>(options => options.UseSqlServer(eventConnectionString));

        services.AddScoped<Publisher>();
        services.AddScoped<IMediatorHandler, AiQc.Infrastructure.Bus.MediatorHandler>();
        services.AddScoped<IEventStoreRepository, EventStoreSqlRepository>();
        services.AddScoped<IEventStore, SqlEventStore>();

        // Repositories - đăng ký repository mới ở đây
        services.AddScoped<ITopicRepository, TopicRepository>();

        // ---------- AI QC (v0.1) ----------
        services.AddScoped<IQcProjectRepository, QcProjectRepository>();
        services.AddScoped<IQcEnvironmentRepository, QcEnvironmentRepository>();
        services.AddScoped<ITestRunRepository, TestRunRepository>();
        services.AddScoped<IQcAuditRepository, QcAuditRepository>();
        services.AddSingleton<IQcAssetCatalog, QcAssetCatalog>();
        services.AddScoped<IRunDispatcher, RunDispatcher>();
        services.AddSingleton<IEvidenceStore, MinioEvidenceStore>();
        // AI Gateway: interface chung từ v0.1; Claude CLI mặc định tắt (chờ gate C0/C1), CI dùng fake.
        services.AddSingleton<IAiProvider, FakeAiProvider>();
        services.AddSingleton<IAiProvider, ClaudeCliProvider>();
        services.AddSingleton<AiGateway>();

        // RabbitMQ / MassTransit (bật bằng RabbitConfig:RabbitEnabled)
        services.AddRabbitMQ(configuration);

        services.AddSingleton<IFlurlClientFactory, PerBaseUrlFlurlClientFactory>();

        // Redis
        var redisConfig = configuration.GetSection("Redis").Get<RedisConfig>();
        if (redisConfig is not null && !string.IsNullOrWhiteSpace(redisConfig.Server))
        {
            var redisConnectConfig = new ConfigurationOptions
            {
                EndPoints = { redisConfig.Server },
                Password = redisConfig.Password,
                DefaultDatabase = redisConfig.DbId,
                AbortOnConnectFail = false,
            };
            services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(redisConnectConfig));
            services.AddStackExchangeRedisCache(options => options.ConfigurationOptions = redisConnectConfig);
        }
        else
        {
            services.AddDistributedMemoryCache();
        }

        services.Configure<FileUploadConfig>(configuration.GetSection("FileUpload"));
    }

    public void Configure(WebApplication application, IWebHostEnvironment webHostEnvironment)
    {
        if (IsConsulEnabled(application.Configuration))
            application.UseConsul(application.Lifetime);
    }

    private static bool IsConsulEnabled(IConfiguration configuration)
        => !string.IsNullOrWhiteSpace(configuration["ConsulOptions:ConsulAddress"]);
}
