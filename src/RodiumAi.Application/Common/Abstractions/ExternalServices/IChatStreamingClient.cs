namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IChatStreamingClient
{
    IAsyncEnumerable<ChatCompletionChunk> StreamAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default);
}
