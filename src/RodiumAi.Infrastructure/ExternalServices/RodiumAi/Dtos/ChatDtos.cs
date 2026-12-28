using System.Text.Json;
using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure.Dtos;

internal sealed record ChatContentPartDto(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("text")] string? Text = null,
    [property: JsonPropertyName("image_url")] ChatImageUrlDto? ImageUrl = null);

internal sealed record ChatImageUrlDto(
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("detail")] string? Detail = null);

internal sealed record ChatMessageDto(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] object Content);

internal sealed record ChatToolDto(
    [property: JsonPropertyName("type")] string Type = "function",
    [property: JsonPropertyName("function")] ChatToolFunctionDto? Function = null);

internal sealed record ChatToolFunctionDto(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("description")] string? Description = null,
    [property: JsonPropertyName("parameters")] JsonElement? Parameters = null);

internal sealed record ChatCompletionRequestDto(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessageDto> Messages,
    [property: JsonPropertyName("temperature")] double? Temperature = null,
    [property: JsonPropertyName("max_tokens")] int? MaxTokens = null,
    [property: JsonPropertyName("max_completion_tokens")] int? MaxCompletionTokens = null,
    [property: JsonPropertyName("top_p")] double? TopP = null,
    [property: JsonPropertyName("stop")] object? Stop = null,
    [property: JsonPropertyName("tools")] IReadOnlyList<ChatToolDto>? Tools = null,
    [property: JsonPropertyName("tool_choice")] object? ToolChoice = null,
    [property: JsonPropertyName("response_format")] object? ResponseFormat = null,
    [property: JsonPropertyName("n")] int? N = null,
    [property: JsonPropertyName("seed")] int? Seed = null,
    [property: JsonPropertyName("session_id")] string? SessionId = null,
    [property: JsonPropertyName("frequency_penalty")] double? FrequencyPenalty = null,
    [property: JsonPropertyName("presence_penalty")] double? PresencePenalty = null,
    [property: JsonPropertyName("user")] string? User = null,
    [property: JsonPropertyName("logit_bias")] IReadOnlyDictionary<string, int>? LogitBias = null,
    [property: JsonPropertyName("logprobs")] bool? Logprobs = null,
    [property: JsonPropertyName("top_logprobs")] int? TopLogprobs = null,
    [property: JsonPropertyName("parallel_tool_calls")] bool? ParallelToolCalls = null,
    [property: JsonPropertyName("store")] bool? Store = null,
    [property: JsonPropertyName("service_tier")] string? ServiceTier = null,
    [property: JsonPropertyName("reasoning_effort")] string? ReasoningEffort = null,
    [property: JsonPropertyName("stream")] bool? Stream = null);

internal sealed record MessageDto(
    [property: JsonPropertyName("role")] string? Role,
    [property: JsonPropertyName("content")] string? Content);

internal sealed record ChoiceDto(
    [property: JsonPropertyName("index")] int Index,
    [property: JsonPropertyName("message")] MessageDto? Message,
    [property: JsonPropertyName("finish_reason")] string? FinishReason);

internal sealed record PromptTokensDetailsDto(
    [property: JsonPropertyName("cached_tokens")] int? CachedTokens = null);

internal sealed record CompletionTokensDetailsDto(
    [property: JsonPropertyName("reasoning_tokens")] int? ReasoningTokens = null,
    [property: JsonPropertyName("audio_tokens")] int? AudioTokens = null);

internal sealed record UsageDto(
    [property: JsonPropertyName("prompt_tokens")] int PromptTokens,
    [property: JsonPropertyName("completion_tokens")] int CompletionTokens,
    [property: JsonPropertyName("total_tokens")] int TotalTokens,
    [property: JsonPropertyName("prompt_tokens_details")] PromptTokensDetailsDto? PromptTokensDetails = null,
    [property: JsonPropertyName("completion_tokens_details")] CompletionTokensDetailsDto? CompletionTokensDetails = null);

internal sealed record RodiumAiRoutingDto(
    [property: JsonPropertyName("cost_rodi")] decimal? CostRodi = null);

internal sealed record ChatCompletionResponseDto(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("choices")] IReadOnlyList<ChoiceDto>? Choices,
    [property: JsonPropertyName("usage")] UsageDto? Usage,
    [property: JsonPropertyName("cost_rodi")] decimal? CostRodi = null,
    [property: JsonPropertyName("rodiumai")] RodiumAiRoutingDto? Rodiumai = null,
    [property: JsonPropertyName("routing")] JsonElement? Routing = null,
    [property: JsonPropertyName("rodiumai_routing")] JsonElement? RodiumaiRouting = null);

internal sealed record DeltaDto(
    [property: JsonPropertyName("role")] string? Role,
    [property: JsonPropertyName("content")] string? Content);

internal sealed record StreamChoiceDto(
    [property: JsonPropertyName("index")] int Index,
    [property: JsonPropertyName("delta")] DeltaDto? Delta,
    [property: JsonPropertyName("finish_reason")] string? FinishReason);

internal sealed record ChatCompletionChunkDto(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("choices")] IReadOnlyList<StreamChoiceDto>? Choices,
    [property: JsonPropertyName("usage")] UsageDto? Usage,
    [property: JsonPropertyName("error")] ErrorBodyDto? Error,
    [property: JsonPropertyName("routing")] JsonElement? Routing = null,
    [property: JsonPropertyName("rodiumai_routing")] JsonElement? RodiumaiRouting = null);