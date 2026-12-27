namespace RodiumAi.Domain;

using System.Text.Json;

public sealed record ChatCompletionChunk(
    string Id,
    string Model,
    string? Content,
    string? FinishReason = null,
    ChatUsage? Usage = null,
    RoutingInfo? Routing = null,
    JsonElement? Raw = null);
