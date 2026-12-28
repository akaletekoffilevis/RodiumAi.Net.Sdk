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
        var (response, raw) = await http.SendWithRawAsync<ChatCompletionResponseDto>(
            HttpMethod.Post, "chat/completions", dto, cancellationToken).ConfigureAwait(false);

        var choices = response.Choices ?? Array.Empty<ChoiceDto>();
        if (choices.Count == 0)
            throw new RodiumAiException(null, "Reponse vide de l'API RodiumAI.", "empty_response");

        var choice = choices[0];
        var content = choice.Message?.Content ?? string.Empty;
        var model = string.IsNullOrWhiteSpace(response.Model) ? request.Model! : response.Model!;

        var mappedChoices = choices
            .Select(c => new ChatChoice(c.Index, c.Message?.Content ?? string.Empty, c.FinishReason))
            .ToList();

        var usage = response.Usage is null
            ? null
            : new ChatUsage(
                response.Usage.PromptTokens,
                response.Usage.CompletionTokens,
                response.Usage.TotalTokens,
                response.Usage.PromptTokensDetails?.CachedTokens ?? 0,
                response.Usage.CompletionTokensDetails?.ReasoningTokens ?? 0);

        var costRodi = response.CostRodi ?? response.Rodiumai?.CostRodi;

        RoutingInfo? routing = null;
        if (response.RodiumaiRouting is { } rr) routing = RoutingInfo.FromJson(rr);
        else if (response.Routing is { } r) routing = RoutingInfo.FromJson(r);
        routing ??= http.LastRouting;

        return new ChatCompletion(
            response.Id ?? string.Empty,
            model,
            content,
            usage,
            choice.FinishReason,
            costRodi,
            routing,
            raw,
            mappedChoices);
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
            JsonDocument? document = null;
            try
            {
                document = JsonDocument.Parse(payload);
            }
            catch (JsonException ex)
            {
                throw new RodiumAiException(null, "Reponse JSON invalide de l'API RodiumAI.", "invalid_json", null, ex);
            }

            using (document)
            {
                var raw = document.RootElement.Clone();

                ChatCompletionChunkDto? chunk;
                try
                {
                    chunk = document.RootElement.Deserialize<ChatCompletionChunkDto>(RodiumAiJson.Options);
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
                    : new ChatUsage(
                        chunk.Usage.PromptTokens,
                        chunk.Usage.CompletionTokens,
                        chunk.Usage.TotalTokens,
                        chunk.Usage.PromptTokensDetails?.CachedTokens ?? 0,
                        chunk.Usage.CompletionTokensDetails?.ReasoningTokens ?? 0);

                RoutingInfo? routing = null;
                if (chunk.RodiumaiRouting is { } rr) routing = RoutingInfo.FromJson(rr);
                else if (chunk.Routing is { } r) routing = RoutingInfo.FromJson(r);
                routing ??= http.LastRouting;

                yield return new ChatCompletionChunk(
                    chunk.Id ?? string.Empty,
                    string.IsNullOrWhiteSpace(chunk.Model) ? requestedModel : chunk.Model!,
                    choice?.Delta?.Content,
                    choice?.FinishReason,
                    usage,
                    routing,
                    raw);
            }
        }
    }

    private static ChatCompletionRequestDto BuildRequest(ChatCompletionRequest request)
    {
        var messages = request.Messages.Select(m => new ChatMessageDto(
            m.Role.ToString().ToLowerInvariant(),
            BuildContent(m))).ToList();

        ChatToolDto[]? tools = null;
        if (request.Tools is { } t)
        {
            tools = t.Select(x => new ChatToolDto(
                "function",
                new ChatToolFunctionDto(x.Name, x.Description, x.Parameters))).ToArray();
        }

        object? toolChoice = request.ToolChoice;
        if (request.ToolChoice is ChatToolChoice ctc)
        {
            toolChoice = ctc.FunctionName is not null
                ? new { type = "function", function = new { name = ctc.FunctionName } }
                : ctc.Mode;
        }

        object? responseFormat = request.ResponseFormat;
        if (request.ResponseFormat is ChatResponseFormat crf)
        {
            responseFormat = crf.JsonSchema is { } js
                ? new { type = crf.Type, json_schema = js }
                : crf.Type;
        }

        return new ChatCompletionRequestDto(
            request.Model!,
            messages,
            request.Temperature,
            request.MaxTokens,
            request.MaxCompletionTokens,
            request.TopP,
            request.Stop,
            tools,
            toolChoice,
            responseFormat,
            request.N,
            request.Seed,
            request.SessionId,
            request.FrequencyPenalty,
            request.PresencePenalty,
            request.User,
            request.LogitBias,
            request.Logprobs,
            request.TopLogprobs,
            request.ParallelToolCalls,
            request.Store,
            request.ServiceTier,
            request.ReasoningEffort);
    }

    private static object BuildContent(ChatMessage m)
    {
        if (m.Parts is { Count: > 0 })
        {
            var parts = new List<ChatContentPartDto>();
            foreach (var p in m.Parts)
            {
                if (p is ChatTextPart tp)
                    parts.Add(new ChatContentPartDto("text", tp.Text));
                else if (p is ChatImageUrlPart ip)
                    parts.Add(new ChatContentPartDto("image_url", null, new ChatImageUrlDto(ip.Url, ip.Detail)));
            }
            return parts;
        }
        return m.Content;
    }
}