using System.Net;

namespace RodiumAi.Domain;

public sealed class RodiumAiTimeoutException : RodiumAiException
{
    public TimeSpan Elapsed { get; }

    public RodiumAiTimeoutException(
        TimeSpan elapsed,
        string? requestId = null,
        string? fixSuggestion = null,
        string? docsUrl = null)
        : base(HttpStatusCode.RequestTimeout, "La requete a expire (timeout).", "timeout", requestId, null, null, fixSuggestion, docsUrl)
    {
        Elapsed = elapsed;
    }
}