using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AiQc.Api.ViewModels.Qc;
using AiQc.Application.Commands.Qc;
using AiQc.Application.Queries.Qc;
using AiQc.Core.Context;
using AiQc.Core.Mediator;
using AiQc.Domain.Models.Qc;

namespace AiQc.Api.Controllers;

/// <summary>Project và Environment (Mục 11). Admin cấu hình; mọi role đăng nhập được đọc.</summary>
[Route("api/projects")]
public class QcProjectController(IMediatorHandler mediator, IContextUser context, ILogger<QcProjectController> logger)
    : QcControllerBase(mediator, context, logger)
{
    [HttpGet]
    public async Task<IActionResult> GetAll() => Ok(await _mediator.Send(new QcProjectsQuery()));

    [HttpPost]
    [Authorize(Roles = QcRoles.Admin)]
    public async Task<IActionResult> Create([FromBody] QcProjectCreateRequest req)
    {
        var result = await _mediator.SendCommandWithResult(new CreateQcProjectCommand(req.Name, req.Description));
        return result.IsValid ? Ok(new { result.Data.Id, result.Data.Name }) : Problem(result);
    }

    [HttpPost("{projectId:guid}/environments")]
    [Authorize(Roles = QcRoles.Admin)]
    public async Task<IActionResult> CreateEnvironment(Guid projectId, [FromBody] QcEnvironmentCreateRequest req)
    {
        var result = await _mediator.SendCommandWithResult(new CreateQcEnvironmentCommand
        {
            ProjectId = projectId, Name = req.Name, BaseUrl = req.BaseUrl,
            AllowedHosts = req.AllowedHosts, AllowWrite = req.AllowWrite, SecretRef = req.SecretRef,
        });
        // Không trả SecretRef.
        return result.IsValid ? Ok(new { result.Data.Id, result.Data.Name, result.Data.BaseUrl }) : Problem(result);
    }
}
