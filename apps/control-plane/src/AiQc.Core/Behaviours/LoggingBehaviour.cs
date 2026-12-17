using MediatR.Pipeline;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace AiQc.Core.Behaviours;

public class LoggingBehaviour<TRequest> : IRequestPreProcessor<TRequest> where TRequest : notnull
{
    private readonly ILogger _logger;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public LoggingBehaviour(ILogger<TRequest> logger,
        IHttpContextAccessor httpContextAccessor)
    {
        _logger = logger;
        _httpContextAccessor = httpContextAccessor;
    }

    public static IList<string> RequestLogs = new List<string>()
    {
    };

    public async Task Process(TRequest request, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var requestFullName = typeof(TRequest).FullName;
        if (RequestLogs.Contains(requestName))
        {
            _logger.LogDebug("API Request: {Name}, Content: {@Request}", requestFullName, request);
        }
    }
}
