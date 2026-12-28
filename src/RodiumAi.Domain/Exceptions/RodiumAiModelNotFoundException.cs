using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiModelNotFoundException : RodiumAiException
{
    public RodiumAiModelNotFoundException(
        string message,
        string? requestId = null,
        string? errorCode = null,
        string? fixSuggestion = null,
        string? docsUrl = null)
        : base(HttpStatusCode.NotFound, message, errorCode, requestId, null, null, fixSuggestion, docsUrl)
    {
    }
}