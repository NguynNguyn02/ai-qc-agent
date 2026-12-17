using MediatR;
using Microsoft.Extensions.Logging;

namespace AiQc.Core.Behaviours;

public class UnhandledExceptionBehaviour<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
{
    private readonly ILogger<TRequest> _logger;

    public UnhandledExceptionBehaviour(ILogger<TRequest> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        try
        {
            return await next();
        }
        catch (TaskCanceledException ex)
        {
            var requestName = typeof(TRequest).Name;
            var exType = ex.GetType().Name;
            _logger.LogWarning("{exType} for Request {Name} {@Request}", exType, requestName, request);
            throw;
        }
        catch (Exception ex)
        {
            var requestName = typeof(TRequest).Name;
            var exType = ex.GetType().Name;
            _logger.LogError("{exType} for Request {Name} {@Request}", exType, requestName, request);
            _logger.LogError(ex, ex.Message);
        }
        return default;
    }
}
