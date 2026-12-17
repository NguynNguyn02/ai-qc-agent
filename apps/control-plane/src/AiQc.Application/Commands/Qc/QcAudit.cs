using AiQc.Core.Context;
using AiQc.Domain.Models.Qc;

namespace AiQc.Application.Commands.Qc;

internal static class QcAudit
{
    public static QcAuditEvent Of(IContextUser user, string action, string resource, string? detail = null, string? actor = null) => new()
    {
        Actor = actor ?? (user.IsAutenticated() ? user.UserName ?? user.GetUserId().ToString() : "anonymous"),
        Action = action,
        Resource = resource,
        Detail = detail,
        CorrelationId = user.GetHttpContext()?.TraceIdentifier,
    };
}
