using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure.Dtos;

internal sealed record ErrorBodyDto(
    [property: JsonPropertyName("code")] string? Code,
    [property: JsonPropertyName("type")] string? Type,
    [property: JsonPropertyName("message")] string? Message,
    [property: JsonPropertyName("param")] string? Param,
    [property: JsonPropertyName("request_id")] string? RequestId);

internal sealed record ErrorEnvelopeDto(
    ErrorBodyDto? Error,
    string? Code,
    string? Message,
    string? RequestId);