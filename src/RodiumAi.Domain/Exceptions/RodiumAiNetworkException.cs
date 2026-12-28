namespace RodiumAi.Domain;

public sealed class RodiumAiNetworkException : RodiumAiException
{
    public RodiumAiNetworkException(
        string message,
        Exception? innerException = null,
        string? requestId = null,
        string? fixSuggestion = null,
        string? docsUrl = null)
        : base(null, message, "network_error", requestId, innerException, null, fixSuggestion, docsUrl)
    {
    }
}