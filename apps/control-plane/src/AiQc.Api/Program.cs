using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using MediatR.NotificationPublishers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Serilog;
using Serilog.Events;
using Serilog.Exceptions;
using Serilog.Sinks.Elasticsearch;
using AiQc.Core.Configuration;
using AiQc.Core.Context;
using AiQc.Core.DistributedLock;
using AiQc.Core.Filter;
using AiQc.Core.Idempotent.IdempotentAPI.Cache.Redis;
using AiQc.Core.Idempotent.IdempotentAPI.Core;
using AiQc.Core.Idempotent.IdempotentAPI.Extensions.DependencyInjection;
using AiQc.Core.TelegramSink;

var builder = WebApplication.CreateBuilder(args);

// ---------- Cấu hình ----------
builder.Configuration
    .SetBasePath(builder.Environment.ContentRootPath)
    .AddJsonFile("appsettings.json", true, true)
    .AddJsonFile("appsettings.Serilog.json", true, true)
    .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true, true)
    .AddEnvironmentVariables();

var appConfig = builder.Configuration.GetSection("AppConfig").Get<AppConfig>() ?? new AppConfig();
builder.Services.AddSingleton(appConfig);

// ---------- MVC ----------
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});
builder.Services.AddRouting(options => options.LowercaseUrls = true);
builder.Services.AddControllers(options =>
{
    options.Filters.Add<ApiExceptionFilter>();
    options.Conventions.Add(new RoutePrefix(new RouteAttribute(appConfig.UrlPrefix ?? "")));
});

// CORS cho frontend Vue
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (allowedOrigins.Length > 0)
            policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials();
        else
            policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
    });
});

// ---------- Redis: idempotent API + distributed lock (chỉ khi có cấu hình Redis:Server) ----------
var redisServer = builder.Configuration["Redis:Server"];
if (!string.IsNullOrWhiteSpace(redisServer))
{
    builder.Services.AddIdempotentAPI(new IdempotencyOptions()
    {
        ExpiresInMilliseconds = 5000,
    });
    builder.Services.AddIdempotentRedisCache(builder.Configuration);
    builder.Services.AddRedLock(builder.Configuration);
}

builder.Services.AddHealthChecks();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "AI QC Control Plane", Version = "v1" });
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme()
    {
        Name = "Authorization",
        Type = SecuritySchemeType.ApiKey,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Authorization header. Nhập: Bearer {token}",
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// ---------- MediatR (CQRS) ----------
builder.Services.AddMediatR(cfg =>
{
    // Handler (Command/Query) nằm trong project Application
    cfg.RegisterServicesFromAssembly(typeof(AiQc.Application.StartupApplication).Assembly);
    cfg.NotificationPublisher = new TaskWhenAllPublisher();
    cfg.NotificationPublisherType = typeof(TaskWhenAllPublisher);
});

// ---------- JWT ----------
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException("Thiếu cấu hình Jwt:Key (đặt trong appsettings.Development.json hoặc biến môi trường Jwt__Key).");

builder.Services.AddAuthentication(auth =>
{
    auth.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    auth.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(x =>
{
    x.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = !string.IsNullOrEmpty(builder.Configuration["Jwt:Audience"]),
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = builder.Configuration["Jwt:Issuer"],
        ValidAudience = builder.Configuration["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        // Mỗi role là một claim "role" riêng để [Authorize(Roles=...)] hoạt động.
        NameClaimType = "name",
        RoleClaimType = "role",
    };
    x.SecurityTokenValidators.Clear();
    x.SecurityTokenValidators.Add(new JwtSecurityTokenHandler
    {
        MapInboundClaims = false
    });

    x.Events = new JwtBearerEvents()
    {
        OnAuthenticationFailed = c =>
        {
            c.NoResult();
            c.Response.StatusCode = StatusCodes.Status401Unauthorized;
            c.Response.ContentType = "text/plain";

            if (builder.Environment.IsDevelopment())
                return c.Response.WriteAsync(c.Exception.ToString());

            return c.Response.WriteAsync("An error occured processing your authentication.");
        }
    };
});

// ---------- Logging (Serilog) ----------
var logConfig = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .Enrich.WithExceptionDetails()
    .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName)
    .ReadFrom.Configuration(builder.Configuration);

if (!string.IsNullOrWhiteSpace(builder.Configuration["Serilog:Elastic"]))
{
    logConfig = logConfig.WriteTo.Elasticsearch(ConfigureElasticSink(builder.Configuration, builder.Environment.EnvironmentName));
}

var telegramToken = builder.Configuration["TelegramToken"];
var telegramChatId = builder.Configuration["TelegramChatId"];
if (!string.IsNullOrWhiteSpace(telegramToken) && !string.IsNullOrWhiteSpace(telegramChatId))
{
    logConfig.WriteTo.Telegram(botToken: telegramToken,
        chatId: telegramChatId,
        includeStackTrace: true,
        applicationName: typeof(AiQc.Application.Assembly).Namespace!,
        restrictedToMinimumLevel: LogEventLevel.Warning);
}

Log.Logger = logConfig.CreateLogger();
builder.Host.UseSerilog();

builder.Services.AddAspNetUserConfiguration();

// Tự tìm và chạy mọi IStartupApplication (Infrastructure, Application, ...)
AiQc.Core.StartupBase.ConfigureServices(builder.Services, builder.Configuration);

var app = builder.Build();

AiQc.Core.StartupBase.ConfigureRequestPipeline(app, builder.Environment);

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}

app.UseSwagger(c =>
{
    c.RouteTemplate = string.IsNullOrEmpty(appConfig.UrlPrefix)
        ? "swagger/{documentName}/swagger.json"
        : appConfig.UrlPrefix + "/swagger/{documentName}/swagger.json";
});
app.UseSwaggerUI(c =>
{
    c.RoutePrefix = string.IsNullOrEmpty(appConfig.UrlPrefix) ? "swagger" : $"{appConfig.UrlPrefix}/swagger";
    c.SwaggerEndpoint(string.IsNullOrEmpty(appConfig.UrlPrefix) ? "/swagger/v1/swagger.json" : $"/{appConfig.UrlPrefix}/swagger/v1/swagger.json", "AiQc-api");
});

app.UseRouting();
app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health");
app.Run();

ElasticsearchSinkOptions ConfigureElasticSink(IConfigurationRoot configuration, string environment)
{
    return new ElasticsearchSinkOptions(new Uri(configuration["Serilog:Elastic"]!))
    {
        AutoRegisterTemplate = true,
        IndexFormat = $"{Assembly.GetExecutingAssembly().GetName().Name!.ToLower().Replace(".", "-")}-{environment?.ToLower().Replace(".", "-")}-{DateTime.UtcNow:yyyy-MM}"
    };
}
