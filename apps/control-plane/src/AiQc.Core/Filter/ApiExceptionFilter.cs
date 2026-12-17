using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Logging;
using AiQc.Core.Domain;
using AiQc.Core.Exceptions;

namespace AiQc.Core.Filter;

public class ApiExceptionFilter : ExceptionFilterAttribute
{
    private readonly IDictionary<Type, Action<ExceptionContext>> _exceptionHandlers;

    private readonly ILogger _logger;

    public ApiExceptionFilter(ILogger<ApiExceptionFilter> logger)
    {
        _logger = logger;

        _exceptionHandlers = new Dictionary<Type, Action<ExceptionContext>>
        {
            {typeof(ForbidenException), HandleForbidenExceptionException},
            {typeof(RequireOTPAuthorizeException), HandleRequireOTPAuthorizeException},
            {typeof(ValidationException), HandleValidationException},
            {typeof(FluentValidation.ValidationException), HandleValidationExceptionFluentValidation},
            {typeof(MessageException), HandleMessageException},
            { typeof(HttpMessageException), HandleHttpMessageException },
            {typeof(DataNotFoundException), HandleDataNotFoundException},
        };
    }

    public override void OnException(ExceptionContext context)
    {
        _logger.LogError(context.Exception.Message);
        HandleException(context);

        base.OnException(context);
    }

    private void HandleException(ExceptionContext context)
    {
        var type = context.Exception.GetType();
        if (_exceptionHandlers.ContainsKey(type))
        {
            _exceptionHandlers[type].Invoke(context);
            return;
        }

        HandleUnknownException(context);
    }

    private void HandleUnknownException(ExceptionContext context)
    {
        var details = new ProblemDetails
        {
            Status = StatusCodes.Status502BadGateway,
            Title = context.Exception.Message,
            Type = context.Exception.GetType().Name
        };

        context.Result = new ObjectResult(details)
        {
            StatusCode = StatusCodes.Status502BadGateway
        };

        context.ExceptionHandled = true;
    }

    private void HandleRequireOTPAuthorizeException(ExceptionContext context)
    {

        if (context.Exception is RequireOTPAuthorizeException exception)
        {
            var result = new ValidationResult(exception.Required2FA);
            context.Result = new ObjectResult(result)
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }

        context.ExceptionHandled = true;
    }

    private void HandleForbidenExceptionException(ExceptionContext context)
    {

        if (context.Exception is ForbidenException exception)
        {
            var result = new
            {
                Message = exception.Message,
            };
            context.Result = new ObjectResult(result)
            {
                StatusCode = StatusCodes.Status403Forbidden
            };
        }

        context.ExceptionHandled = true;
    }

    private void HandleValidationException(ExceptionContext context)
    {

        if (context.Exception is ValidationException exception)
        {
            var details = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = string.Join(", ", exception.ErrorCode),
            };

            if (exception?.ErrorsData is not null)
            {
                details.Extensions = new Dictionary<string, object?>()
                {
                    { "fields", exception.ErrorsData }
                };
            }
            context.Result = new ObjectResult(details)
            {
                StatusCode = StatusCodes.Status400BadRequest
            };
        }

        context.ExceptionHandled = true;
    }

    private void HandleValidationExceptionFluentValidation(ExceptionContext context)
    {

        if (context.Exception is FluentValidation.ValidationException exception)
        {

            var details = new ProblemDetails
            {
                Title = exception.Message,
            };

            context.Result = new ObjectResult(details)
            {
                StatusCode = StatusCodes.Status400BadRequest
            };
        }

        context.ExceptionHandled = true;
    }


    private void HandleMessageException(ExceptionContext context)
    {

        if (context.Exception is MessageException exception)
        {
            var details = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = exception.Message,
                Type = string.Join(", ", exception.ErrorCode)
            };
            context.Result = new ObjectResult(details)
            {
                StatusCode = StatusCodes.Status400BadRequest
            };
        }

        context.ExceptionHandled = true;
    }

    private void HandleDataNotFoundException(ExceptionContext context)
    {

        if (context.Exception is DataNotFoundException exception)
        {
            var details = new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Type = exception.GetType().Name
            };
            context.Result = new ObjectResult(details)
            {
                StatusCode = StatusCodes.Status404NotFound
            };
        }

        context.ExceptionHandled = true;
    }

    private void HandleHttpMessageException(ExceptionContext context)
    {
        if (context.Exception is HttpMessageException exception)
        {
            var details = new ProblemDetails
            {
                Status = exception.Status,
                Title = exception.Message,
                Type = exception.ErrorCode
            };

            context.Result = new ObjectResult(details)
            {
                StatusCode = exception.Status
            };
        }

        context.ExceptionHandled = true;
    }


}
