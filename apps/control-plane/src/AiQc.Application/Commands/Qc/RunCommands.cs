using System.Text.Json;
using FluentValidation;
using MediatR;
using AiQc.Domain.Interfaces.Qc;
using AiQc.Core.Context;
using AiQc.Core.Domain;
using AiQc.Core.Messaging;
using AiQc.Domain.Interfaces.Qc;
using AiQc.Domain.Models.Qc;

namespace AiQc.Application.Commands.Qc;

public static class QcErrorCodes
{
    public const string NotFound = "NOT_FOUND";
    public const string Conflict = "CONFLICT";
    public const string Blocked = "BLOCKED";
}

// ---------------- Tạo run ----------------

public class CreateRunCommand : CommandResult<TestRun>
{
    public Guid ProjectId { get; set; }
    public string EnvironmentName { get; set; } = null!;
    public string JourneyId { get; set; } = null!;
    public string Purpose { get; set; } = RunPurpose.DevPreview;
    public string? Build { get; set; }
    public string? IdempotencyKey { get; set; }
}

public class CreateRunCommandValidation : AbstractValidator<CreateRunCommand>
{
    public CreateRunCommandValidation()
    {
        RuleFor(c => c.JourneyId).NotEmpty().Matches("^[A-Za-z0-9_-]{1,64}$");
        RuleFor(c => c.EnvironmentName).NotEmpty();
        RuleFor(c => c.Purpose).Must(p => RunPurpose.AllowedInV01.Contains(p))
            .WithMessage($"v0.1 chỉ hỗ trợ purpose: {string.Join(", ", RunPurpose.AllowedInV01)}");
        RuleFor(c => c.Build).MaximumLength(100);
        RuleFor(c => c.IdempotencyKey).MaximumLength(100);
    }
}

internal class CreateRunCommandHandler(
    ITestRunRepository runs,
    IQcEnvironmentRepository envs,
    IQcAuditRepository audit,
    IQcAssetCatalog catalog,
    IRunDispatcher dispatcher,
    IContextUser user) : CommandHandler, IRequestHandler<CreateRunCommand, ValidationResult<TestRun>>
{
    public async Task<ValidationResult<TestRun>> Handle(CreateRunCommand r, CancellationToken ct)
    {
        // Idempotency: cùng key trả lại run cũ, không tạo trùng.
        if (!string.IsNullOrWhiteSpace(r.IdempotencyKey))
        {
            var existing = await runs.GetByIdempotencyKey(r.ProjectId, r.IdempotencyKey);
            if (existing is not null) { r.SetDataResult(existing); return r.ValidationResult; }
        }

        var env = await envs.GetByName(r.ProjectId, r.EnvironmentName);
        if (env is null) { r.ErrorCode("Môi trường không tồn tại trong project", QcErrorCodes.NotFound); return r.ValidationResult; }

        var bundle = catalog.LoadBundle(r.JourneyId);
        if (bundle is null) { r.ErrorCode($"Không tìm thấy journey {r.JourneyId}", QcErrorCodes.NotFound); return r.ValidationResult; }

        // Fail-closed theo purpose: DevPreview nhận Provisional; Shadow trở đi chỉ Approved.
        string[] allowed = r.Purpose == RunPurpose.DevPreview ? ["Approved", "Provisional"] : ["Approved"];
        var bad = new[] { bundle.Journey, bundle.Oracle, bundle.Fixture }.FirstOrDefault(a => !allowed.Contains(a.Status));
        if (bad is not null)
        {
            r.ErrorCode($"{bad.Kind} {bad.Id} đang {bad.Status}, không được chạy với purpose {r.Purpose}", QcErrorCodes.Blocked);
            return r.ValidationResult;
        }

        var run = new TestRun
        {
            ProjectId = r.ProjectId,
            EnvironmentId = env.Id,
            JourneyId = bundle.Journey.Id,
            JourneyVersion = bundle.Journey.Version,
            Purpose = r.Purpose,
            Build = r.Build,
            IdempotencyKey = string.IsNullOrWhiteSpace(r.IdempotencyKey) ? null : r.IdempotencyKey,
            JourneySha256 = bundle.Journey.Sha256,
            OracleSha256 = bundle.Oracle.Sha256,
            FixtureSha256 = bundle.Fixture.Sha256,
        };
        run.SetCreated(user.IsAutenticated() ? user.GetUserId() : null);
        var attempt = new TestAttempt { RunId = run.Id, AttemptNo = 1 };
        runs.Add(run);
        runs.AddAttempt(attempt);
        audit.Add(QcAudit.Of(user, "run.create", $"run/{run.Id}", $"journey={run.JourneyId}@{run.JourneyVersion} purpose={run.Purpose} env={env.Name}"));
        await Commit(runs.UnitOfWork);

        await dispatcher.DispatchAsync(new RunJob(
            run.Id, attempt.Id, run.JourneyId, run.Purpose,
            new RunJobEnvironment(env.BaseUrl, env.AllowedHostList(), env.AllowWrite),
            new RunJobPins(run.JourneySha256, run.OracleSha256, run.FixtureSha256)), ct);

        r.SetDataResult(run);
        return r.ValidationResult;
    }
}

// ---------------- Hủy run ----------------

public class CancelRunCommand(Guid runId) : CommandResult
{
    public Guid RunId { get; } = runId;
}

internal class CancelRunCommandHandler(ITestRunRepository runs, IQcAuditRepository audit, IContextUser user)
    : CommandHandler, IRequestHandler<CancelRunCommand, ValidationResult>
{
    public async Task<ValidationResult> Handle(CancelRunCommand r, CancellationToken ct)
    {
        var run = await runs.GetWithAttempts(r.RunId);
        if (run is null) { r.ErrorCode("Không tìm thấy run", QcErrorCodes.NotFound); return r.ValidationResult; }
        if (run.Status is RunStatus.Completed or RunStatus.Cancelled) { r.ErrorCode($"Run đã {run.Status}", QcErrorCodes.Conflict); return r.ValidationResult; }
        run.Status = RunStatus.Cancelled;
        run.FinishedDate = DateTime.Now;
        run.SetModified(user.IsAutenticated() ? user.GetUserId() : null);
        foreach (var a in run.Attempts.Where(a => a.Status is RunStatus.Queued or RunStatus.Running))
        {
            a.Status = RunStatus.Cancelled;
            a.FinishedDate = DateTime.Now;
            runs.UpdateAttempt(a);
        }
        runs.Update(run);
        audit.Add(QcAudit.Of(user, "run.cancel", $"run/{run.Id}"));
        await Commit(runs.UnitOfWork);
        return r.ValidationResult;
    }
}

// ---------------- Worker nhận lease ----------------

public class StartAttemptCommand(Guid attemptId, TimeSpan lease) : CommandResult
{
    public Guid AttemptId { get; } = attemptId;
    public TimeSpan Lease { get; } = lease;
}

internal class StartAttemptCommandHandler(ITestRunRepository runs, IQcAuditRepository audit, IContextUser user)
    : CommandHandler, IRequestHandler<StartAttemptCommand, ValidationResult>
{
    public async Task<ValidationResult> Handle(StartAttemptCommand r, CancellationToken ct)
    {
        var attempt = await runs.GetAttempt(r.AttemptId);
        if (attempt is null) { r.ErrorCode("Không tìm thấy attempt", QcErrorCodes.NotFound); return r.ValidationResult; }
        // Queue at-least-once: chỉ attempt Queued mới được nhận, lần giao lại sẽ bị 409 và worker bỏ qua.
        if (attempt.Status != RunStatus.Queued) { r.ErrorCode($"Attempt đang {attempt.Status}", QcErrorCodes.Conflict); return r.ValidationResult; }
        var run = (await runs.GetById(attempt.RunId))!;

        attempt.Status = RunStatus.Running;
        attempt.StartedDate = DateTime.Now;
        attempt.LeaseExpiresAt = DateTime.Now.Add(r.Lease);
        run.Status = RunStatus.Running;
        runs.UpdateAttempt(attempt);
        runs.Update(run);
        audit.Add(QcAudit.Of(user, "attempt.start", $"attempt/{attempt.Id}", actor: "browser-worker"));
        await Commit(runs.UnitOfWork);
        return r.ValidationResult;
    }
}

// ---------------- Worker báo kết quả ----------------

public class ReportedEvidence
{
    public string Name { get; set; } = null!;
    public string? CaseId { get; set; }
    public string ObjectKey { get; set; } = null!;
    public string Sha256 { get; set; } = null!;
    public long Bytes { get; set; }
    public string ContentType { get; set; } = "application/octet-stream";
}

public class ReportAttemptResultCommand : CommandResult
{
    public Guid AttemptId { get; set; }
    public string Status { get; set; } = RunStatus.Completed;
    public string Verdict { get; set; } = null!;
    public string? Error { get; set; }
    public JsonElement? Cases { get; set; }
    public JsonElement? Assertions { get; set; }
    public JsonElement? Steps { get; set; }
    public JsonElement? BlockedRequests { get; set; }
    public List<ReportedEvidence> Evidence { get; set; } = [];
}

public class ReportAttemptResultCommandValidation : AbstractValidator<ReportAttemptResultCommand>
{
    public ReportAttemptResultCommandValidation()
    {
        RuleFor(c => c.Verdict).Must(v => Verdicts.All.Contains(v)).WithMessage("Verdict không hợp lệ");
        RuleFor(c => c.Status).Must(s => s is RunStatus.Completed or RunStatus.Errored);
        RuleForEach(c => c.Evidence).ChildRules(e =>
        {
            e.RuleFor(x => x.Sha256).Matches("^[a-f0-9]{64}$");
            e.RuleFor(x => x.ObjectKey).NotEmpty().MaximumLength(500).Must(k => !k.Contains(".."));
        });
    }
}

internal class ReportAttemptResultCommandHandler(ITestRunRepository runs, IQcAuditRepository audit, IContextUser user)
    : CommandHandler, IRequestHandler<ReportAttemptResultCommand, ValidationResult>
{
    public async Task<ValidationResult> Handle(ReportAttemptResultCommand r, CancellationToken ct)
    {
        var attempt = await runs.GetAttempt(r.AttemptId);
        if (attempt is null) { r.ErrorCode("Không tìm thấy attempt", QcErrorCodes.NotFound); return r.ValidationResult; }
        // Lease hết hạn hoặc attempt không còn Running => không cho worker cũ ghi kết quả (Mục 11).
        if (attempt.Status != RunStatus.Running || attempt.LeaseExpiresAt < DateTime.Now)
        {
            r.ErrorCode("Attempt không còn giữ lease hợp lệ", QcErrorCodes.Conflict);
            return r.ValidationResult;
        }
        var run = (await runs.GetById(attempt.RunId))!;

        attempt.Status = r.Status;
        attempt.Verdict = r.Verdict;
        attempt.Error = r.Error is { Length: > 2000 } ? r.Error[..2000] : r.Error;
        attempt.FinishedDate = DateTime.Now;
        attempt.CasesJson = r.Cases?.GetRawText();
        attempt.AssertionsJson = r.Assertions?.GetRawText();
        attempt.StepsJson = r.Steps?.GetRawText();
        attempt.BlockedRequestsJson = r.BlockedRequests?.GetRawText();
        runs.UpdateAttempt(attempt);
        foreach (var e in r.Evidence)
        {
            runs.AddEvidence(new Evidence
            {
                AttemptId = attempt.Id, Name = e.Name, CaseId = e.CaseId, ObjectKey = e.ObjectKey,
                Sha256 = e.Sha256, Bytes = e.Bytes, ContentType = e.ContentType,
            });
        }

        run.Status = r.Status;
        run.Verdict = r.Verdict;
        run.FinishedDate = DateTime.Now;
        runs.Update(run);
        audit.Add(QcAudit.Of(user, "attempt.result", $"attempt/{attempt.Id}", $"verdict={r.Verdict}", actor: "browser-worker"));
        await Commit(runs.UnitOfWork);
        return r.ValidationResult;
    }
}
