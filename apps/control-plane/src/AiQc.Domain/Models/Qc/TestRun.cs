using AiQc.Core.Domain;

namespace AiQc.Domain.Models.Qc;

/// <summary>
/// Một lần chạy journey trên một môi trường. Pin hash journey/oracle/fixture lúc tạo;
/// worker kiểm lại hash trước khi thực thi (fail-closed).
/// </summary>
public class TestRun : AuditableEntity, IAggregateRoot
{
    public Guid ProjectId { get; set; }
    public Guid EnvironmentId { get; set; }
    public string JourneyId { get; set; } = null!;
    public int JourneyVersion { get; set; }
    public string Purpose { get; set; } = RunPurpose.DevPreview;
    public string? Build { get; set; }
    public string Status { get; set; } = RunStatus.Queued;
    public string? Verdict { get; set; }
    public string JourneySha256 { get; set; } = null!;
    public string OracleSha256 { get; set; } = null!;
    public string FixtureSha256 { get; set; } = null!;
    public string? IdempotencyKey { get; set; }
    public DateTime? FinishedDate { get; set; }

    public List<TestAttempt> Attempts { get; set; } = [];
}

public class TestAttempt : Entity
{
    public Guid RunId { get; set; }
    public int AttemptNo { get; set; } = 1;
    public string Status { get; set; } = RunStatus.Queued;
    public string? Verdict { get; set; }
    public string? Error { get; set; }
    public DateTime? LeaseExpiresAt { get; set; }
    public DateTime? StartedDate { get; set; }
    public DateTime? FinishedDate { get; set; }
    /// <summary>JSON: kết quả từng case / assertion / bước, như worker báo về.</summary>
    public string? CasesJson { get; set; }
    public string? AssertionsJson { get; set; }
    public string? StepsJson { get; set; }
    public string? BlockedRequestsJson { get; set; }

    public List<Evidence> Evidence { get; set; } = [];
}

/// <summary>Bằng chứng đã lọc, có checksum và hạn lưu (Mục 5.1, 12).</summary>
public class Evidence : Entity
{
    public Guid AttemptId { get; set; }
    public string Name { get; set; } = null!;
    public string? CaseId { get; set; }
    public string ObjectKey { get; set; } = null!;
    public string Sha256 { get; set; } = null!;
    public long Bytes { get; set; }
    public string ContentType { get; set; } = "application/octet-stream";
    public string Redaction { get; set; } = "none-mock-data";
    public DateTime RetainUntil { get; set; } = DateTime.Now.AddDays(90);
}
