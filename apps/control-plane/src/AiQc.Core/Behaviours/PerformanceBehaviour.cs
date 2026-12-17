using System.Diagnostics;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AiQc.Core.Behaviours;

public class PerformanceBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private readonly ILogger<TRequest> _logger;
    private readonly Stopwatch _timer;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PerformanceBehaviour(ILogger<TRequest> logger, IHttpContextAccessor httpContextAccessor)
    {
        _timer = new Stopwatch();
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public static IList<string> RequestLogs = new List<string>()
    {
    };

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        _timer.Start();

        var response = await next();

        _timer.Stop();

        var requestName = typeof(TRequest).Name;
        var requestFullName = typeof(TRequest).FullName;

        var elapsedMilliseconds = _timer.ElapsedMilliseconds;

        if (elapsedMilliseconds <= 12000)
            return response;


        _logger.LogWarning(
            "Long Running Request: {Name} ({ElapsedMilliseconds} milliseconds) {@Request}",
            requestName, elapsedMilliseconds, request);

        return response;
    }
}
