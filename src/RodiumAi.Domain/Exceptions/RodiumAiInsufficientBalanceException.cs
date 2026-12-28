using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiInsufficientBalanceException : RodiumAiException
{
    public RodiumAiInsufficientBalanceException(
        string message,
        string? requestId = null,
        string? errorCode = null,
        string? fixSuggestion = null,
        string? docsUrl = null)
        : base(HttpStatusCode.PaymentRequired, message, errorCode, requestId, null, null, fixSuggestion, docsUrl)
    {
    }
}