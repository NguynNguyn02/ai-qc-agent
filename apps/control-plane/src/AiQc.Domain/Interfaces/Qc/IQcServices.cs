namespace AiQc.Domain.Interfaces.Qc;

/// <summary>Thông tin một tài sản QC đã duyệt (journey/oracle/fixture) đọc từ thư mục qc-assets.</summary>
public record QcAssetInfo(string Kind, string Id, int Version, string Status, string Sha256, string File);

public record QcAssetBundle(QcAssetInfo Journey, QcAssetInfo Oracle, QcAssetInfo Fixture);

/// <summary>Danh mục tài sản QC. v0.1: file YAML được review qua Git, AI không có quyền ghi.</summary>
public interface IQcAssetCatalog
{
    IReadOnlyList<QcAssetInfo> ListJourneys();
    QcAssetBundle? LoadBundle(string journeyId);
}

/// <summary>Job gửi cho Browser Worker. Control Plane không điều khiển browser trực tiếp.</summary>
public record RunJob(
    Guid RunId,
    Guid AttemptId,
    string JourneyId,
    string Purpose,
    RunJobEnvironment Environment,
    RunJobPins Pins);

public record RunJobEnvironment(string BaseUrl, string[] AllowedHosts, bool AllowWrite);

public record RunJobPins(string JourneySha256, string OracleSha256, string FixtureSha256);

public interface IRunDispatcher
{
    Task DispatchAsync(RunJob job, CancellationToken ct);
}

public interface IEvidenceStore
{
    Task<Stream?> OpenAsync(string objectKey, CancellationToken ct);
}
