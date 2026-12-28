namespace RodiumAi.Domain;

public sealed record AnthropicMessageResponse(
    string Id,
    string Type,
    string Role,
    string Content,
    string Model,
    string? StopReason = null,
    AnthropicUsage? Usage = null);