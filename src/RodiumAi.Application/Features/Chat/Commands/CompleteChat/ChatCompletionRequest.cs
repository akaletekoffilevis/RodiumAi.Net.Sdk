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
    string? SessionId = null,
    int? MaxCompletionTokens = null,
    double? FrequencyPenalty = null,
    double? PresencePenalty = null,
    string? User = null,
    IReadOnlyDictionary<string, int>? LogitBias = null,
    bool? Logprobs = null,
    int? TopLogprobs = null,
    bool? ParallelToolCalls = null,
    bool? Store = null,
    string? ServiceTier = null,
    string? ReasoningEffort = null);