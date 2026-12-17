using AiQc.Core.Exceptions;

namespace AiQc.Core.Exceptions;

public class FloatDataTypeNotSupportedException : FopException
{
    public FloatDataTypeNotSupportedException(string message) : base(message) { }
}
