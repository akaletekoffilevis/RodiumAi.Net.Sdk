namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IChatCompletionClient
{
    Task<ChatCompletion> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default);

    IAsyncEnumerable<ChatCompletionChunk> StreamAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default);
}