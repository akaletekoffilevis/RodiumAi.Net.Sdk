namespace RodiumAi.Infrastructure.Dtos;

internal sealed record ErrorBodyDto(
    string? Code,
    string? Type,
    string? Message,
    string? Param,
    string? RequestId);

internal sealed record ErrorEnvelopeDto(
    ErrorBodyDto? Error,
    string? Code,
    string? Message,
    string? RequestId);