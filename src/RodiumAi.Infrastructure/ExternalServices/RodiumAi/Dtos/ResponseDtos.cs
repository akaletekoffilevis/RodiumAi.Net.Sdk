using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure.Dtos;

internal sealed record ResponseInputItemDto(
    [property: JsonPropertyName("role")] string? Role = null,
    [property: JsonPropertyName("content")] string? Content = null);

internal sealed record ResponseRequestDto(
    [property: JsonPropertyName("model")] string Model,
    [property: JsonPropertyName("input")] object Input,
    [property: JsonPropertyName("instructions")] string? Instructions = null,
    [property: JsonPropertyName("max_output_tokens")] int? MaxOutputTokens = null,
    [property: JsonPropertyName("temperature")] double? Temperature = null,
    [property: JsonPropertyName("stream")] bool? Stream = null);

internal sealed record ResponseOutputItemDto(
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("content")] IReadOnlyList<AnthropicContentBlockDto>? Content);

internal sealed record ResponseUsageDto(
    [property: JsonPropertyName("input_tokens")] int? InputTokens = null,
    [property: JsonPropertyName("output_tokens")] int? OutputTokens = null,
    [property: JsonPropertyName("total_tokens")] int? TotalTokens = null);

internal sealed record ResponseResultDto(
    [property: JsonPropertyName("id")] string? Id,
    [property: JsonPropertyName("status")] string? Status,
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("output")] IReadOnlyList<ResponseOutputItemDto>? Output,
    [property: JsonPropertyName("usage")] ResponseUsageDto? Usage);