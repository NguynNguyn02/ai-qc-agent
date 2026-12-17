using System.Text.Json;
using AiQc.Domain.Interfaces.Qc;
using AiQc.Application.Dtos.Qc;
using AiQc.Core.Queries;
using AiQc.Domain.Interfaces.Qc;
using AiQc.Domain.Models.Qc;

namespace AiQc.Application.Queries.Qc;

public class QcProjectsQuery : IQuery<IEnumerable<QcProjectDto>> { }

public class RecentRunsQuery(Guid? projectId, int take = 50) : IQuery<IEnumerable<TestRunSummaryDto>>
{
    public Guid? ProjectId { get; } = projectId;
    public int Take { get; } = Math.Clamp(take, 1, 200);
}

public class RunDetailQuery(Guid id) : IQuery<TestRunDetailDto?>
{
    public Guid Id { get; } = id;
}

public class JourneyCatalogQuery : IQuery<IEnumerable<QcAssetInfo>> { }

public class EvidenceByIdQuery(Guid id) : IQuery<Evidence?>
{
    public Guid Id { get; } = id;
}

public class RecentAuditQuery(int take = 100) : IQuery<IEnumerable<QcAuditEvent>>
{
    public int Take { get; } = Math.Clamp(take, 1, 500);
}

internal class QcQueryHandler(
    IQcProjectRepository projects,
    IQcEnvironmentRepository envs,
    ITestRunRepository runs,
    IQcAuditRepository audit,
    IQcAssetCatalog catalog) :
    IQueryHandler<QcProjectsQuery, IEnumerable<QcProjectDto>>,
    IQueryHandler<RecentRunsQuery, IEnumerable<TestRunSummaryDto>>,
    IQueryHandler<RunDetailQuery, TestRunDetailDto?>,
    IQueryHandler<JourneyCatalogQuery, IEnumerable<QcAssetInfo>>,
    IQueryHandler<EvidenceByIdQuery, Evidence?>,
    IQueryHandler<RecentAuditQuery, IEnumerable<QcAuditEvent>>
{
    public async Task<IEnumerable<QcProjectDto>> Handle(QcProjectsQuery request, CancellationToken ct)
    {
        var result = new List<QcProjectDto>();
        foreach (var p in (await projects.GetAll()).OrderBy(x => x.Name))
        {
            result.Add(new QcProjectDto
            {
                Id = p.Id, TenantId = p.TenantId, Name = p.Name, Description = p.Description,
                Environments = (await envs.GetByProject(p.Id)).Select(ToDto).ToList(),
            });
        }
        return result;
    }

    public async Task<IEnumerable<TestRunSummaryDto>> Handle(RecentRunsQuery request, CancellationToken ct) =>
        (await runs.GetRecent(request.ProjectId, request.Take)).Select(r => Fill(new TestRunSummaryDto(), r));

    public async Task<TestRunDetailDto?> Handle(RunDetailQuery request, CancellationToken ct)
    {
        var r = await runs.GetWithAttempts(request.Id);
        if (r is null) return null;
        var dto = Fill(new TestRunDetailDto(), r);
        dto.JourneySha256 = r.JourneySha256;
        dto.OracleSha256 = r.OracleSha256;
        dto.FixtureSha256 = r.FixtureSha256;
        dto.Attempts = r.Attempts.OrderBy(a => a.AttemptNo).Select(a => new TestAttemptDto
        {
            Id = a.Id, AttemptNo = a.AttemptNo, Status = a.Status, Verdict = a.Verdict, Error = a.Error,
            StartedDate = a.StartedDate, FinishedDate = a.FinishedDate,
            Cases = Parse(a.CasesJson), Assertions = Parse(a.AssertionsJson), Steps = Parse(a.StepsJson),
            BlockedRequests = Parse(a.BlockedRequestsJson),
            Evidence = a.Evidence.OrderBy(e => e.Name).Select(e => new EvidenceDto
            {
                Id = e.Id, Name = e.Name, CaseId = e.CaseId, Sha256 = e.Sha256, Bytes = e.Bytes, ContentType = e.ContentType,
            }).ToList(),
        }).ToList();
        return dto;
    }

    public Task<IEnumerable<QcAssetInfo>> Handle(JourneyCatalogQuery request, CancellationToken ct) =>
        Task.FromResult<IEnumerable<QcAssetInfo>>(catalog.ListJourneys());

    public Task<Evidence?> Handle(EvidenceByIdQuery request, CancellationToken ct) => runs.GetEvidence(request.Id);

    public async Task<IEnumerable<QcAuditEvent>> Handle(RecentAuditQuery request, CancellationToken ct) => await audit.GetRecent(request.Take);

    private static QcEnvironmentDto ToDto(QcEnvironment e) => new()
    {
        Id = e.Id, ProjectId = e.ProjectId, Name = e.Name, BaseUrl = e.BaseUrl,
        AllowedHosts = e.AllowedHostList(), AllowWrite = e.AllowWrite, PolicyVersion = e.PolicyVersion,
    };

    private static T Fill<T>(T dto, TestRun r) where T : TestRunSummaryDto
    {
        dto.Id = r.Id; dto.ProjectId = r.ProjectId; dto.EnvironmentId = r.EnvironmentId;
        dto.JourneyId = r.JourneyId; dto.JourneyVersion = r.JourneyVersion; dto.Purpose = r.Purpose;
        dto.Build = r.Build; dto.Status = r.Status; dto.Verdict = r.Verdict;
        dto.CreatedDate = r.CreatedDate; dto.FinishedDate = r.FinishedDate;
        return dto;
    }

    private static JsonElement? Parse(string? json) =>
        string.IsNullOrEmpty(json) ? null : JsonDocument.Parse(json).RootElement.Clone();
}
