using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiAuthenticationException : RodiumAiException
{
    public RodiumAiAuthenticationException(
        HttpStatusCode statusCode,
        string message,
        string? errorCode = null,
        string? requestId = null)
        : base(statusCode, message, errorCode, requestId)
    {
    }
}