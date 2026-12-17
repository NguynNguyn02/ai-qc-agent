using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using AiQc.Domain.Models.Qc;
using AiQc.Infrastructure.Context;

namespace AiQc.Infrastructure.Ai;

/// <summary>
/// AI Gateway tối thiểu (Mục 5.1, 22): chọn provider theo cấu hình, lọc capability trước khi gọi,
/// audit từng lần gọi. Không fallback ngầm. v0.1: AI chỉ chạy shadow, journey vẫn replay xác định.
/// </summary>
public class AiGateway(IEnumerable<IAiProvider> providers, IConfiguration config, IServiceScopeFactory scopes)
{
    public string Primary => config["Ai:PrimaryProvider"] ?? "fake";

    public IEnumerable<object> Describe() => providers.Select(p => new
    {
        p.Name,
        p.Capabilities,
        IsPrimary = p.Name == Primary,
        Enabled = p is not ClaudeCliProvider cli || cli.Enabled,
    });

    public async Task<AiResult> InvokeAsync(AiRequest req, CancellationToken ct)
    {
        var provider = providers.FirstOrDefault(p => p.Name == Primary);
        AiResult result;
        if (provider is null)
            result = new AiResult(AiStatus.Unavailable, null, "Không có provider", Primary, null, 0, null, req.RequestId);
        else if (req.RequiredCapabilities.Contains("vision") && !provider.Capabilities.Vision)
            result = new AiResult(AiStatus.UnsupportedCapability, null, "Provider không hỗ trợ vision", provider.Name, null, 0, null, req.RequestId);
        else
            result = await provider.InvokeAsync(req, ct);

        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Set<ModelInvocationAudit>().Add(new ModelInvocationAudit
        {
            RequestId = req.RequestId, RunId = req.RunId, TaskType = req.TaskType, Provider = result.Provider,
            Model = result.Model, Status = result.Status.ToString(), LatencyMs = result.LatencyMs, UsageTokens = result.UsageTokens,
        });
        await db.SaveChangesAsync(ct);
        return result;
    }
}
