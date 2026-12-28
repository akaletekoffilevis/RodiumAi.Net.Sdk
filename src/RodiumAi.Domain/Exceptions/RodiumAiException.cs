using System.Net;

namespace RodiumAi.Domain;

public class RodiumAiException : Exception
{
    public HttpStatusCode? StatusCode { get; }
    public string? ErrorCode { get; }
    public string? RequestId { get; }
    public string? Param { get; }
    public string? FixSuggestion { get; }
    public string? DocsUrl { get; }

    public RodiumAiException(
        HttpStatusCode? statusCode,
        string message,
        string? errorCode = null,
        string? requestId = null,
        Exception? innerException = null,
        string? param = null,
        string? fixSuggestion = null,
        string? docsUrl = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        ErrorCode = errorCode;
        RequestId = requestId;
        Param = param;
        FixSuggestion = fixSuggestion;
        DocsUrl = docsUrl;
    }
}