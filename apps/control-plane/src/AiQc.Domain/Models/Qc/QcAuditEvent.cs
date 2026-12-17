using AiQc.Core.Domain;

namespace AiQc.Domain.Models.Qc;

/// <summary>Audit: ai làm gì, trên tài nguyên nào, lúc nào (Mục 11).</summary>
public class QcAuditEvent : Entity, IAggregateRoot
{
    public string Actor { get; set; } = null!;
    public string Action { get; set; } = null!;
    public string Resource { get; set; } = null!;
    public string? CorrelationId { get; set; }
    public string? Detail { get; set; }
    public DateTime At { get; set; } = DateTime.Now;
}

/// <summary>Audit từng lần gọi model (Mục 22). UsageTokens null = không biết, không ghi 0 giả.</summary>
public class ModelInvocationAudit : Entity, IAggregateRoot
{
    public string RequestId { get; set; } = null!;
    public Guid? RunId { get; set; }
    public string TaskType { get; set; } = null!;
    public string Provider { get; set; } = null!;
    public string? Model { get; set; }
    public string Status { get; set; } = null!;
    public long LatencyMs { get; set; }
    public long? UsageTokens { get; set; }
    public DateTime At { get; set; } = DateTime.Now;
}
