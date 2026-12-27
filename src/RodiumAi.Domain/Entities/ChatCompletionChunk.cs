namespace RodiumAi.Domain;

public sealed record ChatCompletionChunk(
    string Id,
    string Model,
    string? Content,
    string? FinishReason = null,
    ChatUsage? Usage = null);
