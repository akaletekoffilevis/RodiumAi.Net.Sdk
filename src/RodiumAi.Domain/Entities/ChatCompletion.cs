namespace RodiumAi.Domain;

using System.Text.Json;

/// <summary>Result of a chat completion request.</summary>
public sealed record ChatCompletion(
    string Id,
    string Model,
    string Content,
    ChatUsage? Usage = null,
    string? FinishReason = null,
    decimal? CostRodi = null,
    RoutingInfo? Routing = null,
    JsonElement? Raw = null,
    IReadOnlyList<ChatChoice>? Choices = null);