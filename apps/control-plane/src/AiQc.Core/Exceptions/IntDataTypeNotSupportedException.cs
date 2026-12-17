using AiQc.Core.Exceptions;

namespace AiQc.Core.Exceptions;

public class IntDataTypeNotSupportedException : FopException
{
    public IntDataTypeNotSupportedException(string message) : base(message) { }
}
