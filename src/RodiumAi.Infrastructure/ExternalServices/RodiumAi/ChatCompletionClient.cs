using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class ChatCompletionClient(RodiumAiHttpClient http) : IChatCompletionClient, IChatStreamingClient
{
    public async Task<ChatCompletion> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default)
    {
        var dto = BuildRequest(request);
        var response = await http.SendAsync<ChatCompletionResponseDto>(
            HttpMethod.Post, "chat/completions", dto, cancellationToken).ConfigureAwait(false);

        var choice = response.Choices?.FirstOrDefault();
        var content = choice?.Message?.Content;
        if (choice is null || string.IsNullOrWhiteSpace(content))
            throw new RodiumAiException(null, "Reponse vide de l'API RodiumAI.", "empty_response");

        var model = string.IsNullOrWhiteSpace(response.Model) ? request.Model! : response.Model!;
        var usage = response.Usage is null
            ? null
            : new ChatUsage(response.Usage.PromptTokens, response.Usage.CompletionTokens, response.Usage.TotalTokens);

        return new ChatCompletion(response.Id ?? string.Empty, model, content!, usage, choice.FinishReason);
    }

    public IAsyncEnumerable<ChatCompletionChunk> StreamAsync(
        ChatCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        var dto = BuildRequest(request) with { Stream = true };
        return StreamCoreAsync(dto, request.Model!, cancellationToken);
    }

    private async IAsyncEnumerable<ChatCompletionChunk> StreamCoreAsync(
        ChatCompletionRequestDto dto,
        string requestedModel,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await foreach (var payload in http.SendStreamAsync(HttpMethod.Post, "chat/completions", dto, cancellationToken).ConfigureAwait(false))
        {
            ChatCompletionChunkDto? chunk;
            try
            {
                chunk = JsonSerializer.Deserialize<ChatCompletionChunkDto>(payload, RodiumAiJson.Options);
            }
            catch (JsonException ex)
            {
                throw new RodiumAiException(null, "Reponse JSON invalide de l'API RodiumAI.", "invalid_json", null, ex);
            }

            if (chunk?.Error is not null)
                throw RodiumAiHttpClient.MapStreamError(payload, chunk.Error.RequestId ?? http.LastRequestId);

            if (chunk is null) continue;

            var choice = chunk.Choices?.FirstOrDefault();
            var usage = chunk.Usage is null
                ? null
                : new ChatUsage(chunk.Usage.PromptTokens, chunk.Usage.CompletionTokens, chunk.Usage.TotalTokens);

            yield return new ChatCompletionChunk(
                chunk.Id ?? string.Empty,
                string.IsNullOrWhiteSpace(chunk.Model) ? requestedModel : chunk.Model!,
                choice?.Delta?.Content,
                choice?.FinishReason,
                usage);
        }
    }

    private static ChatCompletionRequestDto BuildRequest(ChatCompletionRequest request) =>
        new(
            request.Model!,
            request.Messages.Select(m => new ChatMessageDto(m.Role.ToString().ToLowerInvariant(), m.Content)).ToList(),
            request.Temperature,
            request.MaxTokens);
}
