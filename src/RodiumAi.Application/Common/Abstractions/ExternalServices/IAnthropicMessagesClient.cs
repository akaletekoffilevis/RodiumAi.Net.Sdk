namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IAnthropicMessagesClient
{
    Task<AnthropicMessageResponse> CreateAsync(string model, IReadOnlyList<AnthropicMessage> messages, int maxTokens, string? system = null, double? temperature = null, bool stream = false, CancellationToken cancellationToken = default);
    IAsyncEnumerable<string> StreamAsync(string model, IReadOnlyList<AnthropicMessage> messages, int maxTokens, string? system = null, double? temperature = null, CancellationToken cancellationToken = default);
}