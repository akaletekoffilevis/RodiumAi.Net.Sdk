using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiModelNotFoundException : RodiumAiException
{
    public RodiumAiModelNotFoundException(
        string message,
        string? requestId = null,
        string? errorCode = null)
        : base(HttpStatusCode.NotFound, message, errorCode, requestId)
    {
    }
}