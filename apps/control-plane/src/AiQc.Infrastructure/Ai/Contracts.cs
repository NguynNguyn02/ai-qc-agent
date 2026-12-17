namespace AiQc.Infrastructure.Ai;

// Hợp đồng AI Gateway theo Mục 22.2 — không phụ thuộc SDK nhà cung cấp.

public interface IAiProvider
{
    string Name { get; }
    ProviderCapabilities Capabilities { get; }
    Task<AiResult> InvokeAsync(AiRequest request, CancellationToken ct);
}

public record ProviderCapabilities(
    bool Text, bool Vision, bool StructuredOutput, bool Streaming, bool Session,
    bool UsageReporting, int MaxContext, int MaxImageBytes, string AuthMode);

public record AiRequest(
    string RequestId,
    string TenantId,
    Guid? ProjectId,
    Guid? RunId,
    string TaskType,            // spec_lint | plan | ui_action | summarize ...
    string PromptVersion,
    string SchemaVersion,
    string RedactedText,        // chỉ nhận văn bản ĐÃ lọc; không bao giờ có secret/cookie/token
    string[] RequiredCapabilities,
    string? ProviderProfileVersionId,
    TimeSpan Deadline,
    int MaxOutputTokens);

public enum AiStatus { Ok, InvalidInput, UnsupportedCapability, AuthDenied, RateLimited, Timeout, Unavailable, InvalidOutput, BudgetExceeded, SecurityDenied, Disabled }

public record AiResult(
    AiStatus Status,
    string? ValidatedPayload,
    string? TypedError,
    string Provider,
    string? Model,
    long LatencyMs,
    long? UsageTokens,          // null = không biết; KHÔNG ghi 0 giả
    string RequestId);
