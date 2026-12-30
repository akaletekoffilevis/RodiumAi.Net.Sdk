using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

/// <summary>Anthropic Messages resource.</summary>
public sealed class MessagesResource(CreateMessageUseCase create)
{
    public Task<AnthropicMessageResponse> CreateAsync(string model, IReadOnlyList<AnthropicMessage> messages, int maxTokens = 1024, string? system = null, double? temperature = null, CancellationToken cancellationToken = default) =>
        create.ExecuteAsync(model, messages, maxTokens, system, temperature, cancellationToken);

    public IAsyncEnumerable<string> StreamAsync(string model, IReadOnlyList<AnthropicMessage> messages, int maxTokens = 1024, string? system = null, double? temperature = null, CancellationToken cancellationToken = default) =>
        create.StreamAsync(model, messages, maxTokens, system, temperature, cancellationToken);
}