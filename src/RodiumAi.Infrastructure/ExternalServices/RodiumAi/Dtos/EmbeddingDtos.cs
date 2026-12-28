using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure.Dtos;

internal sealed record EmbeddingDto(
    [property: JsonPropertyName("index")] int Index,
    [property: JsonPropertyName("embedding")] IReadOnlyList<double>? Embedding);

internal sealed record EmbeddingResponseDto(
    [property: JsonPropertyName("model")] string? Model,
    [property: JsonPropertyName("data")] IReadOnlyList<EmbeddingDto>? Data,
    [property: JsonPropertyName("usage")] UsageDto? Usage);