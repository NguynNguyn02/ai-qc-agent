using AiQc.Core.Exceptions;

namespace AiQc.Core.Exceptions;

public class EnumDataTypeNotSupportedException : FopException
{
    public EnumDataTypeNotSupportedException(string message) : base(message) { }
}
