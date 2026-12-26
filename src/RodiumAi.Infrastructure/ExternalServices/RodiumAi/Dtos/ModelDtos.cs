using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure.Dtos;

internal sealed record ProviderDto(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("slug")] string? Slug);

internal sealed record ModelDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("rodiumai_provider")] ProviderDto? RodiumaiProvider,
    [property: JsonPropertyName("rodiumai_display_name")] string? RodiumaiDisplayName);

internal sealed record ModelListResponseDto(
    [property: JsonPropertyName("data")] IReadOnlyList<ModelDto>? Data);