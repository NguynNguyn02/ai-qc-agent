using AiQc.Core.Exceptions;

namespace AiQc.Core.Exceptions;

public class DateTimeDataTypeNotSupportedException : FopException
{
    public DateTimeDataTypeNotSupportedException(string message) : base(message) { }

}
