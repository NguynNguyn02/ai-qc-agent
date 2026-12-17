using FluentValidation.Results;
using MediatR;

namespace AiQc.Core.Messaging;

public abstract class Command : Message, IRequest<ValidationResult>
{
    public DateTime Timestamp { get; private set; }
    public ValidationResult ValidationResult { get; set; }

    protected Command()
    {
        Timestamp = DateTime.Now;
        ValidationResult = new ValidationResult();
    }

    public virtual bool IsValid()
    {
        return ValidationResult.IsValid;
    }

    public void Errors(params string[] errorMessages)
    {
        ValidationResult.Errors.AddRange(errorMessages.Select(e => new ValidationFailure()
        {
            ErrorMessage = e
        }));
    }

    public void ErrorCode(string errorMessages, string errorCode)
    {
        ValidationResult.Errors.Add(new ValidationFailure()
        {
            ErrorMessage = errorMessages,
            ErrorCode = errorCode
        });
    }
}

public abstract class CommandResult : Message, IRequest<AiQc.Core.Domain.ValidationResult>
{
    public DateTime Timestamp { get; private set; }
    public AiQc.Core.Domain.ValidationResult ValidationResult { get; set; }

    protected CommandResult()
    {
        Timestamp = DateTime.Now;
        ValidationResult = new AiQc.Core.Domain.ValidationResult();
    }

    protected CommandResult(AiQc.Core.Domain.ValidationResult result)
    {
        Timestamp = DateTime.Now;
        ValidationResult = result;
    }

    public virtual bool IsValid()
    {
        return ValidationResult.IsValid;
    }

    public void Errors(params string[] errorMessages)
    {
        ValidationResult.Errors.AddRange(errorMessages.Select(e => new ValidationFailure()
        {
            ErrorMessage = e
        }));
    }

    public void ErrorCode(string errorMessages, string errorCode)
    {
        ValidationResult.Errors.Add(new ValidationFailure()
        {
            ErrorMessage = errorMessages,
            ErrorCode = errorCode
        });
    }

    public void AddError(string message, string propertyName = "")
    {
        ValidationResult.Errors.Add(new ValidationFailure(propertyName, message));
    }

    public void Errors(params ValidationFailure[]? validationFailures)
    {
        if (validationFailures is not null)
        {
            ValidationResult.Errors.AddRange(validationFailures.Select(e => new ValidationFailure()
            {
                ErrorMessage = e.ErrorMessage,
                ErrorCode = e.ErrorCode,
                PropertyName = e.PropertyName,
            }));
        }
    }
}

public abstract class CommandResult<T> : Message, IRequest<AiQc.Core.Domain.ValidationResult<T>>
{
    public DateTime Timestamp { get; private set; }
    public AiQc.Core.Domain.ValidationResult<T> ValidationResult { get; set; }

    protected CommandResult()
    {
        Timestamp = DateTime.Now;
        ValidationResult = new AiQc.Core.Domain.ValidationResult<T>();
    }

    protected CommandResult(T data)
    {
        Timestamp = DateTime.Now;
        ValidationResult = new AiQc.Core.Domain.ValidationResult<T>(data);
    }

    protected CommandResult(AiQc.Core.Domain.ValidationResult<T> result)
    {
        Timestamp = DateTime.Now;
        ValidationResult = result;
    }

    public void SetDataResult(T data)
    {
        ValidationResult.SetData(data);
    }

    public void Errors(params string[] errorMessages)
    {
        ValidationResult.Errors.AddRange(errorMessages.Select(e => new ValidationFailure()
        {
            ErrorMessage = e
        }));
    }

    public void ErrorCode(string errorMessages, string errorCode)
    {
        ValidationResult.Errors.Add(new ValidationFailure()
        {
            ErrorMessage = errorMessages,
            ErrorCode = errorCode
        });
    }

    public void Errors(params ValidationFailure[]? validationFailures)
    {
        if (validationFailures is not null)
        {
            ValidationResult.Errors.AddRange(validationFailures.Select(e => new ValidationFailure()
            {
                ErrorMessage = e.ErrorMessage,
                ErrorCode = e.ErrorCode,
                PropertyName = e.PropertyName,
            }));
        }
    }

    public bool IsValid => ValidationResult.IsValid;
}