using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiInsufficientBalanceException : RodiumAiException
{
    public RodiumAiInsufficientBalanceException(
        string message,
        string? requestId = null,
        string? errorCode = null)
        : base(HttpStatusCode.PaymentRequired, message, errorCode, requestId)
    {
    }
}