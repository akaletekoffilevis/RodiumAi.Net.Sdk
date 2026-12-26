using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiRateLimitException : RodiumAiException
{
    public TimeSpan? RetryAfter { get; }

    public RodiumAiRateLimitException(
        string message,
        TimeSpan? retryAfter = null,
        string? errorCode = null,
        string? requestId = null)
        : base(HttpStatusCode.TooManyRequests, message, errorCode, requestId)
    {
        RetryAfter = retryAfter;
    }
}