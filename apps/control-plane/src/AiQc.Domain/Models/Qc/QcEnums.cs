namespace AiQc.Domain.Models.Qc;

/// <summary>Purpose bất biến của run (Mục 11). v0.1 chỉ mở DevPreview và Shadow.</summary>
public static class RunPurpose
{
    public const string DevPreview = "DevPreview";
    public const string Shadow = "Shadow";
    public static readonly string[] AllowedInV01 = [DevPreview, Shadow];
}

public static class RunStatus
{
    public const string Queued = "Queued";
    public const string Running = "Running";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
    public const string Errored = "Errored";
}

/// <summary>Verdict nghiệp vụ. Gộp: FAIL &gt; BLOCKED &gt; INCONCLUSIVE &gt; PASS.</summary>
public static class Verdicts
{
    public const string Pass = "PASS";
    public const string Fail = "FAIL";
    public const string Blocked = "BLOCKED";
    public const string Inconclusive = "INCONCLUSIVE";
    public static readonly string[] All = [Pass, Fail, Blocked, Inconclusive];
}

public static class QcRoles
{
    public const string Admin = "admin";
    public const string Qc = "qc";
    public const string Operator = "operator";
    public const string Dev = "dev";
    public const string Auditor = "auditor";
}
