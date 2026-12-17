using FluentValidation.Results;

namespace AiQc.Core.Exceptions;

public class ValidationException : Exception
{
    public ValidationException()
        : base("One or more validation failures have occurred.")
    {
    }

    public ValidationException(IEnumerable<ValidationFailure> failures)
        : base("One or more validation failures have occurred.")
    {

        var detailErrors = new List<string>();
        var detailErrorsData = new Dictionary<string, object>();
        foreach (var validationFailure in failures)
        {
            detailErrors.Add(validationFailure.ErrorMessage);
            if (!string.IsNullOrEmpty(validationFailure.PropertyName))
            {
                detailErrorsData.Add(validationFailure.PropertyName, validationFailure.AttemptedValue);
            }
        }
        ErrorsData = detailErrorsData;
        ErrorCode = detailErrors;
    }

    public ValidationException(string message) : base(message)
    {
        ErrorCode = new List<string> { message };
    }

    public ValidationException(string message, Exception innerException) : base(message, innerException)
    {
    }

    public IList<string> ErrorCode { get; }
    public IDictionary<string, object> ErrorsData { get; }
}
