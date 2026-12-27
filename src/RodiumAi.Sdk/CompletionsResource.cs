using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

public sealed class CompletionsResource(CompleteChatUseCase completeChat)
{
    public Task<ChatCompletion> CreateAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default) =>
        completeChat.ExecuteAsync(request, cancellationToken);

    public IAsyncEnumerable<ChatCompletionChunk> CreateStreamAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default) =>
        completeChat.StreamAsync(request, cancellationToken);
}