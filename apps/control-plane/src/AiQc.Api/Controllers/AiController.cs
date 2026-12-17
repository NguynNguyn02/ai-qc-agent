using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AiQc.Core.Context;
using AiQc.Core.Mediator;
using AiQc.Domain.Models.Qc;
using AiQc.Infrastructure.Ai;

namespace AiQc.Api.Controllers;

/// <summary>Trạng thái AI Gateway. v0.1 không mở endpoint gọi model tự do.</summary>
[Route("api/ai")]
public class AiController(IMediatorHandler mediator, IContextUser context, ILogger<AiController> logger, AiGateway gateway)
    : QcControllerBase(mediator, context, logger)
{
    [HttpGet("providers")]
    [Authorize(Roles = QcRoles.Admin)]
    public IActionResult Providers() => Ok(new { primary = gateway.Primary, providers = gateway.Describe() });
}
