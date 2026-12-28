using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiInvalidRequestException : RodiumAiException
{
    public RodiumAiInvalidRequestException(
        HttpStatusCode? statusCode,
        string message,
        string? errorCode = null,
        string? requestId = null,
        string? param = null,
        string? fixSuggestion = null,
        string? docsUrl = null)
        : base(statusCode, message, errorCode, requestId, null, param, fixSuggestion, docsUrl)
    {
    }
}