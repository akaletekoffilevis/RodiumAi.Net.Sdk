using System.Runtime.CompilerServices;
using System.Text.Json;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class AnthropicMessagesClient(RodiumAiHttpClient http) : IAnthropicMessagesClient
{
    public async Task<AnthropicMessageResponse> CreateAsync(string model, IReadOnlyList<AnthropicMessage> messages, int maxTokens, string? system = null, double? temperature = null, bool stream = false, CancellationToken cancellationToken = default)
    {
        var dto = new AnthropicRequestDto(model, messages.Select(m => new AnthropicMessageDto(m.Role, m.Content)).ToList(), maxTokens, system, temperature, false);
        var resp = await http.SendAsync<AnthropicResponseDto>(HttpMethod.Post, "messages", dto, cancellationToken).ConfigureAwait(false);
        var text = string.Concat((resp.Content ?? Array.Empty<AnthropicContentBlockDto>()).Select(b => b.Text ?? string.Empty));
        var usage = resp.Usage is null ? null : new AnthropicUsage(resp.Usage.InputTokens, resp.Usage.OutputTokens, resp.Usage.CacheCreationInputTokens, resp.Usage.CacheReadInputTokens);
        return new AnthropicMessageResponse(resp.Id ?? string.Empty, resp.Type ?? "message", resp.Role ?? "assistant", text, resp.Model ?? model, resp.StopReason, usage);
    }

    public async IAsyncEnumerable<string> StreamAsync(string model, IReadOnlyList<AnthropicMessage> messages, int maxTokens, string? system = null, double? temperature = null, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var dto = new AnthropicRequestDto(model, messages.Select(m => new AnthropicMessageDto(m.Role, m.Content)).ToList(), maxTokens, system, temperature, true);
        await foreach (var payload in http.SendStreamAsync(HttpMethod.Post, "messages", dto, cancellationToken).ConfigureAwait(false))
        {
            JsonDocument? doc = null;
            try { doc = JsonDocument.Parse(payload); } catch (JsonException) { continue; }
            using (doc)
            {
                if (!doc.RootElement.TryGetProperty("type", out var t)) continue;
                var type = t.GetString();
                if (type == "content_block_delta" && doc.RootElement.TryGetProperty("delta", out var d) && d.TryGetProperty("text", out var txt))
                {
                    var text = txt.GetString();
                    if (!string.IsNullOrEmpty(text)) yield return text!;
                }
                else if (type == "message_stop")
                {
                    yield break;
                }
            }
        }
    }
}