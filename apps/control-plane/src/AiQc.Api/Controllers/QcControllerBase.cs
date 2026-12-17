using Microsoft.AspNetCore.Mvc;
using AiQc.Application.Commands.Qc;
using AiQc.Core.Context;
using AiQc.Core.Mediator;

namespace AiQc.Api.Controllers;

/// <summary>Base cho controller AI QC: đổi mã lỗi nghiệp vụ sang HTTP status (404/409/422).</summary>
public abstract class QcControllerBase(IMediatorHandler mediator, IContextUser context, ILogger logger)
    : BaseController(mediator, context, logger)
{
    protected IActionResult Problem(FluentValidation.Results.ValidationResult result)
    {
        var codes = result.Errors.Select(e => e.ErrorCode).ToHashSet();
        var body = new { errors = result.Errors.Select(e => new { e.PropertyName, e.ErrorMessage, e.ErrorCode }) };
        if (codes.Contains(QcErrorCodes.NotFound)) return NotFound(body);
        if (codes.Contains(QcErrorCodes.Conflict)) return Conflict(body);
        if (codes.Contains(QcErrorCodes.Blocked)) return UnprocessableEntity(body);
        return BadRequest(body);
    }
}
