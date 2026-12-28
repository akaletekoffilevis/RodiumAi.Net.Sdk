namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class CreateMessageUseCase(IAnthropicMessagesClient client)
{
    public Task<AnthropicMessageResponse> ExecuteAsync(string model, IReadOnlyList<AnthropicMessage> messages, int maxTokens = 1024, string? system = null, double? temperature = null, CancellationToken cancellationToken = default) =>
        client.CreateAsync(model, messages, maxTokens, system, temperature, false, cancellationToken);

    public IAsyncEnumerable<string> StreamAsync(string model, IReadOnlyList<AnthropicMessage> messages, int maxTokens = 1024, string? system = null, double? temperature = null, CancellationToken cancellationToken = default) =>
        client.StreamAsync(model, messages, maxTokens, system, temperature, cancellationToken);
}