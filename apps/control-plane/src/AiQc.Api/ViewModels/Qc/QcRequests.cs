using AiQc.Domain.Models.Qc;

namespace AiQc.Api.ViewModels.Qc;

public record QcProjectCreateRequest(string Name, string? Description);

public record QcEnvironmentCreateRequest(string Name, string BaseUrl, string[] AllowedHosts, bool AllowWrite, string? SecretRef);

public class RunCreateRequest
{
    public Guid ProjectId { get; set; }
    public string EnvironmentName { get; set; } = null!;
    public string JourneyId { get; set; } = null!;
    public string Purpose { get; set; } = RunPurpose.DevPreview;
    public string? Build { get; set; }
}

public record DevTokenRequest(string Username, string[] Roles);
