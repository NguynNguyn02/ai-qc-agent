using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using AiQc.Domain.Interfaces.Qc;

namespace AiQc.Infrastructure.Qc;

/// <summary>
/// Gửi RunJob vào queue RabbitMQ qua MassTransit của base (RabbitConfig:RabbitEnabled=true).
/// Worker TypeScript đọc envelope MassTransit (trường "message").
/// </summary>
internal class RunDispatcher(IServiceProvider sp, IConfiguration config, ILogger<RunDispatcher> log) : IRunDispatcher
{
    public async Task DispatchAsync(RunJob job, CancellationToken ct)
    {
        var sender = sp.GetService<ISendEndpointProvider>();
        if (sender is null)
        {
            log.LogWarning("RabbitMQ chưa bật (RabbitConfig:RabbitEnabled=false). Run {RunId} sẽ nằm ở trạng thái Queued.", job.RunId);
            return;
        }
        var queue = config["Qc:RunQueue"] ?? "qc.runs";
        var endpoint = await sender.GetSendEndpoint(new Uri($"queue:{queue}"));
        await endpoint.Send(job, ct);
        log.LogInformation("Đã gửi run {RunId} vào queue {Queue}", job.RunId, queue);
    }
}
