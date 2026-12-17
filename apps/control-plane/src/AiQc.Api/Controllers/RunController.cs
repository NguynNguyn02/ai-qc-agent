using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AiQc.Api.ViewModels.Qc;
using AiQc.Application.Commands.Qc;
using AiQc.Application.Queries.Qc;
using AiQc.Core.Context;
using AiQc.Core.Mediator;
using AiQc.Domain.Interfaces.Qc;
using AiQc.Domain.Models.Qc;

namespace AiQc.Api.Controllers;

/// <summary>Run (Mục 11, 13). Operator/QC tạo và dừng run trong scope; DEV/Auditor chỉ đọc.</summary>
[Route("api/runs")]
public class RunController(IMediatorHandler mediator, IContextUser context, ILogger<RunController> logger, IEvidenceStore evidenceStore)
    : QcControllerBase(mediator, context, logger)
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] Guid? projectId, [FromQuery] int take = 50) =>
        Ok(await _mediator.Send(new RecentRunsQuery(projectId, take)));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id)
    {
        var run = await _mediator.Send(new RunDetailQuery(id));
        return run is null ? NotFound() : Ok(run);
    }

    /// <summary>Tạo run. Header Idempotency-Key tùy chọn: gửi lại cùng key trả về run cũ.</summary>
    [HttpPost]
    [Authorize(Roles = $"{QcRoles.Operator},{QcRoles.Qc},{QcRoles.Dev}")]
    public async Task<IActionResult> Create([FromBody] RunCreateRequest req, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey)
    {
        // DEV chỉ được chạy DevPreview (không vào KPI hay Release Evidence).
        if (User.IsInRole(QcRoles.Dev) && !User.IsInRole(QcRoles.Qc) && !User.IsInRole(QcRoles.Operator) && req.Purpose != RunPurpose.DevPreview)
            return Forbid();

        var result = await _mediator.SendCommandWithResult(new CreateRunCommand
        {
            ProjectId = req.ProjectId, EnvironmentName = req.EnvironmentName, JourneyId = req.JourneyId,
            Purpose = req.Purpose, Build = req.Build, IdempotencyKey = idempotencyKey,
        });
        if (!result.IsValid) return Problem(result);
        return Accepted($"/api/runs/{result.Data.Id}", new { result.Data.Id, result.Data.Status });
    }

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = $"{QcRoles.Operator},{QcRoles.Qc}")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var result = await _mediator.SendCommandResult(new CancelRunCommand(id));
        return result.IsValid ? NoContent() : Problem(result);
    }

    [HttpGet("journeys")]
    public async Task<IActionResult> Journeys() => Ok(await _mediator.Send(new JourneyCatalogQuery()));

    [HttpGet("evidence/{evidenceId:guid}")]
    public async Task<IActionResult> Evidence(Guid evidenceId, CancellationToken ct)
    {
        var meta = await _mediator.Send(new EvidenceByIdQuery(evidenceId));
        if (meta is null) return NotFound();
        var stream = await evidenceStore.OpenAsync(meta.ObjectKey, ct);
        return stream is null ? NotFound() : File(stream, meta.ContentType);
    }

    [HttpGet("audit")]
    [Authorize(Roles = $"{QcRoles.Auditor},{QcRoles.Admin},{QcRoles.Qc}")]
    public async Task<IActionResult> Audit([FromQuery] int take = 100) => Ok(await _mediator.Send(new RecentAuditQuery(take)));
}
