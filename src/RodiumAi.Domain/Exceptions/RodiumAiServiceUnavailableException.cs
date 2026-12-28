using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiServiceUnavailableException : RodiumAiException
{
    public RodiumAiServiceUnavailableException(
        string message,
        string? requestId = null,
        string? errorCode = null,
        string? fixSuggestion = null,
        string? docsUrl = null)
        : base(HttpStatusCode.ServiceUnavailable, message, errorCode, requestId, null, null, fixSuggestion, docsUrl)
    {
    }
}