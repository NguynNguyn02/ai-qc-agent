namespace AiQc.Infrastructure.Ai;

/// <summary>Provider giả cho CI/dev: không gọi model thật, trả payload cố định để kiểm hợp đồng.</summary>
public class FakeAiProvider : IAiProvider
{
    public string Name => "fake";
    public ProviderCapabilities Capabilities { get; } = new(true, false, true, false, false, false, 8_000, 0, "none");

    public Task<AiResult> InvokeAsync(AiRequest request, CancellationToken ct) =>
        Task.FromResult(new AiResult(AiStatus.Ok,
            """{"action":"observe","capture":["order.code"]}""",
            null, Name, "fake-1", 1, null, request.RequestId));
}
