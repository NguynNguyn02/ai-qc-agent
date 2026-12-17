using AiQc.Core.Exceptions;

namespace AiQc.Core.Exceptions;

public class FilterOperatorNotFoundException : FopException
{
    public FilterOperatorNotFoundException(string message) : base(message)
    {
    }
}
