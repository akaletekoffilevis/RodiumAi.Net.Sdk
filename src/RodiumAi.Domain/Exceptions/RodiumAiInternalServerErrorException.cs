using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiInternalServerErrorException : RodiumAiException
{
    public RodiumAiInternalServerErrorException(
        string message,
        string? requestId = null,
        string? errorCode = null,
        string? fixSuggestion = null,
        string? docsUrl = null)
        : base(HttpStatusCode.InternalServerError, message, errorCode, requestId, null, null, fixSuggestion, docsUrl)
    {
    }
}