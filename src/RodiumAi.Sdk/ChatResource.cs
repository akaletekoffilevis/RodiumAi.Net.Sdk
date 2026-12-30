using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

/// <summary>Chat completions resource.</summary>
public sealed class ChatResource(CompleteChatUseCase completeChat)
{
    public CompletionsResource Completions { get; } = new(completeChat);

    public Task<ChatCompletion> CompleteAsync(string prompt, string? model = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new ArgumentException("Le prompt ne peut pas etre vide.", nameof(prompt));
        return completeChat.ExecuteAsync(
            new ChatCompletionRequest(model, [ChatMessage.User(prompt)]), cancellationToken);
    }

    public Task<ChatCompletion> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default) =>
        completeChat.ExecuteAsync(request, cancellationToken);

    public IAsyncEnumerable<ChatCompletionChunk> CompleteStreamAsync(
        string prompt, string? model = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new ArgumentException("Le prompt ne peut pas etre vide.", nameof(prompt));
        return completeChat.StreamAsync(
            new ChatCompletionRequest(model, [ChatMessage.User(prompt)]), cancellationToken);
    }

    public IAsyncEnumerable<ChatCompletionChunk> CompleteStreamAsync(
        ChatCompletionRequest request, CancellationToken cancellationToken = default) =>
        completeChat.StreamAsync(request, cancellationToken);
}