using AiQc.Core.Domain;

namespace AiQc.Domain.Models.Qc;

/// <summary>Project QC (Mục 11). Project thuộc tenant.</summary>
public class QcProject : AuditableEntity, IAggregateRoot
{
    public string TenantId { get; set; } = "local";
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
}
