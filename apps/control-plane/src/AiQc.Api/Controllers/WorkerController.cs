using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AiQc.Application.Commands.Qc;
using AiQc.Core.Context;
using AiQc.Core.Mediator;

namespace AiQc.Api.Controllers;

/// <summary>
/// API nội bộ cho Browser Worker: nhận lease và báo kết quả.
/// Xác thực bằng service token (Qc:WorkerToken). Bản thật nên dùng mTLS/workload identity.
/// </summary>
[Route("api/internal/attempts")]
[AllowAnonymous]
[ApiExplorerSettings(IgnoreApi = true)]
public class WorkerController(IMediatorHandler mediator, IContextUser context, ILogger<WorkerController> logger, IConfiguration config)
    : QcControllerBase(mediator, context, logger)
{
    private bool Authorized()
    {
        var expected = config["Qc:WorkerToken"];
        var got = Request.Headers["x-worker-token"].ToString();
        return !string.IsNullOrEmpty(expected) &&
               CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(got));
    }

    [HttpPost("{attemptId:guid}/start")]
    public async Task<IActionResult> Start(Guid attemptId)
    {
        if (!Authorized()) return Unauthorized();
        var lease = TimeSpan.FromMinutes(config.GetValue("Qc:LeaseMinutes", 10));
        var result = await _mediator.SendCommandResult(new StartAttemptCommand(attemptId, lease));
        return result.IsValid ? Ok() : Problem(result);
    }

    [HttpPost("{attemptId:guid}/result")]
    public async Task<IActionResult> Result(Guid attemptId, [FromBody] ReportAttemptResultCommand body)
    {
        if (!Authorized()) return Unauthorized();
        body.AttemptId = attemptId;
        var result = await _mediator.SendCommandResult(body);
        return result.IsValid ? Ok() : Problem(result);
    }
}
