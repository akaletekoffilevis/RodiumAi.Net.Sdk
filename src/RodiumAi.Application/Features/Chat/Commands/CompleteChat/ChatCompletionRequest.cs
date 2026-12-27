namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed record ChatCompletionRequest(
    string? Model,
    IReadOnlyList<ChatMessage> Messages,
    double? Temperature = null,
    int? MaxTokens = null,
    double? TopP = null,
    object? Stop = null,
    IReadOnlyList<ChatTool>? Tools = null,
    object? ToolChoice = null,
    object? ResponseFormat = null,
    int? N = null,
    int? Seed = null,
    string? SessionId = null);