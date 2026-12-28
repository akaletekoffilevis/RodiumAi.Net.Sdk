using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiRateLimitException : RodiumAiException
{
    public TimeSpan? RetryAfter { get; }

    public RodiumAiRateLimitException(
        string message,
        TimeSpan? retryAfter = null,
        string? errorCode = null,
        string? requestId = null,
        string? fixSuggestion = null,
        string? docsUrl = null)
        : base(HttpStatusCode.TooManyRequests, message, errorCode, requestId, null, null, fixSuggestion, docsUrl)
    {
        RetryAfter = retryAfter;
    }
}