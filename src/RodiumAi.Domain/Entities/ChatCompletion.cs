namespace RodiumAi.Domain;

public sealed record ChatCompletion(
    string Id,
    string Model,
    string Content,
    ChatUsage? Usage = null,
    string? FinishReason = null);