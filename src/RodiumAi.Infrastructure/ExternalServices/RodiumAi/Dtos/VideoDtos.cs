using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure.Dtos;

internal sealed record VideoDataDto(
    [property: JsonPropertyName("url")] string? Url = null,
    [property: JsonPropertyName("b64_json")] string? B64Json = null);

internal sealed record VideoResponseDto(
    [property: JsonPropertyName("id")] string? Id = null,
    [property: JsonPropertyName("data")] IReadOnlyList<VideoDataDto>? Data = null);