using AiQc.Core.Exceptions;

namespace AiQc.Core.Exceptions;

public class DecimalDataTypeNotSupportedException : FopException
{
    public DecimalDataTypeNotSupportedException(string message) : base(message) { }
}
