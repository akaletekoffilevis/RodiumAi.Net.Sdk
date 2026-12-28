namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class CompleteChatUseCase(
    IChatCompletionClient client,
    RodiumAiOptions options,
    IChatStreamingClient? streamingClient = null)
{
    public async Task<ChatCompletion> ExecuteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default) =>
        await client.CompleteAsync(ValidateAndNormalize(request), cancellationToken).ConfigureAwait(false);

    public IAsyncEnumerable<ChatCompletionChunk> StreamAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default)
    {
        var streaming = streamingClient ?? throw new InvalidOperationException(
            "Le port de streaming IChatStreamingClient n'est pas configure.");
        return streaming.StreamAsync(ValidateAndNormalize(request), cancellationToken);
    }

    private ChatCompletionRequest ValidateAndNormalize(ChatCompletionRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Messages is null || request.Messages.Count == 0)
            throw new ArgumentException("La liste de messages ne peut pas etre vide.", nameof(request));
        foreach (var message in request.Messages)
        {
            if (message.Parts is null || message.Parts.Count == 0)
            {
                if (string.IsNullOrWhiteSpace(message.Content))
                    throw new ArgumentException("Le contenu d'un message ne peut pas etre vide.", nameof(request));
            }
        }
        if (request.Temperature is { } t && (t < 0 || t > 2))
            throw new ArgumentOutOfRangeException(nameof(request), "La temperature doit etre comprise entre 0 et 2.");
        if (request.MaxTokens is { } m && m <= 0)
            throw new ArgumentOutOfRangeException(nameof(request), "MaxTokens doit etre strictement positif.");
        if (request.TopP is { } tp && (tp < 0 || tp > 1))
            throw new ArgumentOutOfRangeException(nameof(request), "TopP doit etre compris entre 0 et 1.");
        if (request.N is { } n && n <= 0)
            throw new ArgumentOutOfRangeException(nameof(request), "N doit etre strictement positif.");
        if (request.FrequencyPenalty is { } fp && (fp < -2 || fp > 2))
            throw new ArgumentOutOfRangeException(nameof(request), "FrequencyPenalty doit etre compris entre -2 et 2.");
        if (request.PresencePenalty is { } pp && (pp < -2 || pp > 2))
            throw new ArgumentOutOfRangeException(nameof(request), "PresencePenalty doit etre compris entre -2 et 2.");
        if (request.TopLogprobs is { } tl && tl < 0)
            throw new ArgumentOutOfRangeException(nameof(request), "TopLogprobs doit etre positif ou nul.");
        if (request.Stop is string s && string.IsNullOrWhiteSpace(s))
            throw new ArgumentException("Stop ne peut pas etre vide.", nameof(request));
        if (request.Stop is IEnumerable<string> seq && seq.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException("Stop ne peut contenir de chaine vide.", nameof(request));
        if (request.Tools is { } tools)
        {
            foreach (var tool in tools)
            {
                if (string.IsNullOrWhiteSpace(tool.Name))
                    throw new ArgumentException("Le nom d'un outil ne peut pas etre vide.", nameof(request));
            }
        }

        var model = string.IsNullOrWhiteSpace(request.Model) ? options.DefaultModel : request.Model;
        return request with { Model = model };
    }
}
