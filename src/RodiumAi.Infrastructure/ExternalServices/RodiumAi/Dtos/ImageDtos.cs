using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure.Dtos;

internal sealed record ImageDataDto(
    [property: JsonPropertyName("url")] string? Url = null,
    [property: JsonPropertyName("b64_json")] string? B64Json = null,
    [property: JsonPropertyName("revised_prompt")] string? RevisedPrompt = null);

internal sealed record ImageResponseDto(
    [property: JsonPropertyName("created")] long? Created = null,
    [property: JsonPropertyName("data")] IReadOnlyList<ImageDataDto>? Data = null);