namespace AiQc.Application.Dtos.Qc;

public class QcProjectDto
{
    public Guid Id { get; set; }
    public string TenantId { get; set; } = null!;
    public string Name { get; set; } = null!;
    public string? Description { get; set; }
    public List<QcEnvironmentDto> Environments { get; set; } = [];
}

/// <summary>Không chứa SecretRef.</summary>
public class QcEnvironmentDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public string Name { get; set; } = null!;
    public string BaseUrl { get; set; } = null!;
    public string[] AllowedHosts { get; set; } = [];
    public bool AllowWrite { get; set; }
    public string PolicyVersion { get; set; } = null!;
}

public class TestRunSummaryDto
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Guid EnvironmentId { get; set; }
    public string JourneyId { get; set; } = null!;
    public int JourneyVersion { get; set; }
    public string Purpose { get; set; } = null!;
    public string? Build { get; set; }
    public string Status { get; set; } = null!;
    public string? Verdict { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? FinishedDate { get; set; }
}

public class TestRunDetailDto : TestRunSummaryDto
{
    public string JourneySha256 { get; set; } = null!;
    public string OracleSha256 { get; set; } = null!;
    public string FixtureSha256 { get; set; } = null!;
    public List<TestAttemptDto> Attempts { get; set; } = [];
}

public class TestAttemptDto
{
    public Guid Id { get; set; }
    public int AttemptNo { get; set; }
    public string Status { get; set; } = null!;
    public string? Verdict { get; set; }
    public string? Error { get; set; }
    public DateTime? StartedDate { get; set; }
    public DateTime? FinishedDate { get; set; }
    /// <summary>JSON thô do worker báo về (đã lọc).</summary>
    public System.Text.Json.JsonElement? Cases { get; set; }
    public System.Text.Json.JsonElement? Assertions { get; set; }
    public System.Text.Json.JsonElement? Steps { get; set; }
    public System.Text.Json.JsonElement? BlockedRequests { get; set; }
    public List<EvidenceDto> Evidence { get; set; } = [];
}

public class EvidenceDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? CaseId { get; set; }
    public string Sha256 { get; set; } = null!;
    public long Bytes { get; set; }
    public string ContentType { get; set; } = null!;
}
