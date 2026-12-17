using AiQc.Core.Exceptions;

namespace AiQc.Core.Exceptions;

public class DoubleDataTypeNotSupportedException : FopException
{
    public DoubleDataTypeNotSupportedException(string message) : base(message) { }
}
