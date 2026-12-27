using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure.Dtos;

internal sealed record ChatMessageDto(
    [property: JsonPropertyName("role")] string Role,
    [property: JsonPropertyName("content")] string Content);

internal sealed record ChatCompletionRequestDto(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("messages")] IReadOnlyList<ChatMessageDto> Messages,
    [property: JsonPropertyName("temperature")] double? Temperature = null,
    [property: JsonPropertyName("max_tokens")] int? MaxTokens = null,
    [property: JsonPropertyName("stream")] bool? Stream = null);

internal sealed record MessageDto(
    [property: JsonPropertyName("role")] string? Role,
    [property: JsonPropertyName("content")] string? Content);

internal sealed record ChoiceDto(
    [property: JsonPropertyName("index")] int Index,
    [property: JsonPropertyName("message")] MessageDto? Message,
    [property: JsonPropertyName("finish_reason")] string? FinishReason);

internal sealed record UsageDto(
    [property: JsonPropertyName("prompt_tokens")] int PromptTokens,
    [property: JsonPropertyName("completion_tokens")] int CompletionTokens,
    [property: JsonPropertyName("total_tokens")] int TotalTokens);

internal sealed record ChatCompletionResponseDto(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("choices")] IReadOnlyList<ChoiceDto>? Choices,
    [property: JsonPropertyName("usage")] UsageDto? Usage);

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
    [property: JsonPropertyName("error")] ErrorBodyDto? Error);
