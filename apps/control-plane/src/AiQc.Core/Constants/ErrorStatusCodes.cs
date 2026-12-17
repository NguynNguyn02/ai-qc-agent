using Microsoft.AspNetCore.Http;

namespace AiQc.Core.Constants;

public static class ErrorStatusCodes
{
    public const int BadRequest = StatusCodes.Status400BadRequest;
    public const int Unauthorized = StatusCodes.Status401Unauthorized;
    public const int Forbidden = StatusCodes.Status403Forbidden;
    public const int NotFound = StatusCodes.Status404NotFound;
    public const int Conflict = StatusCodes.Status409Conflict;
    public const int Gone = StatusCodes.Status410Gone;
    public const int InternalServerError = StatusCodes.Status500InternalServerError;
}