using AiQc.Core.Domain;

namespace AiQc.Domain.Models.Qc;

/// <summary>
/// Môi trường kiểm thử. AllowedHosts là allowlist host:port duy nhất browser được gọi (Egress control).
/// SecretRef chỉ là tham chiếu tới vault — không bao giờ trả ra API hoặc log.
/// </summary>
public class QcEnvironment : AuditableEntity, IAggregateRoot
{
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = null!;
    public string BaseUrl { get; set; } = null!;
    /// <summary>Danh sách host:port, phân cách bằng dấu phẩy.</summary>
    public string AllowedHosts { get; set; } = "";
    public bool AllowWrite { get; set; }
    public string PolicyVersion { get; set; } = "policy-v1";
    public string? SecretRef { get; set; }

    public string[] AllowedHostList() =>
        AllowedHosts.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
