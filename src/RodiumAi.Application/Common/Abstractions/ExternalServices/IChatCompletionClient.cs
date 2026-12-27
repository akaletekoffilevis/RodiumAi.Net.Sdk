namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IChatCompletionClient
{
    Task<ChatCompletion> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default);
}
