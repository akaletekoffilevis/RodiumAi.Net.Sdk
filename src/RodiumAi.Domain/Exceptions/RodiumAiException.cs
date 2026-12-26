using System.Net;

namespace RodiumAi.Domain;

public class RodiumAiException : Exception
{
    public HttpStatusCode? StatusCode { get; }
    public string? ErrorCode { get; }
    public string? RequestId { get; }

    public RodiumAiException(
        HttpStatusCode? statusCode,
        string message,
        string? errorCode = null,
        string? requestId = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        RequestId = requestId;
    }
}