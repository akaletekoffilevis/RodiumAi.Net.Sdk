using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiPermissionException : RodiumAiAuthenticationException
{
    public RodiumAiPermissionException(
        HttpStatusCode statusCode,
        string message,
        string? errorCode = null,
        string? requestId = null,
        string? param = null)
        : base(statusCode, message, errorCode, requestId, param)
    {
    }
}