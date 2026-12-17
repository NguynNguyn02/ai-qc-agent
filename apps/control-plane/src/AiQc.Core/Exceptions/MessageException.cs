using System.Runtime.Serialization;

namespace AiQc.Core.Exceptions;

public class MessageException : Exception
{
    public string ErrorCode { get; set; }

    public MessageException(string message)
        : base(message)
    {
        ErrorCode = "UNKNOW_ERROR";
    }

    public MessageException(string message, string code)
        : base(message)
    {
        ErrorCode = code;
    }

    public MessageException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    protected MessageException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
    }
}

public class HttpMessageException : MessageException
{
    public int Status { get; set; }

    public HttpMessageException(string code, string message, int status = 400)
        : base(message, code)
    {
        Status = status;
    }
}