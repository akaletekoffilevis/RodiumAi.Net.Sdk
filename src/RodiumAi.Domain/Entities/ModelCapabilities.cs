namespace RodiumAi.Domain;

public sealed record ModelCapabilities(
    int? ContextWindow = null,
    int? MaxOutputTokens = null,
    IReadOnlyList<string>? InputModalities = null,
    IReadOnlyList<string>? OutputModalities = null,
    bool? SupportsStreaming = null,
    bool? SupportsTools = null,
    bool? SupportsVision = null,
    bool? SupportsJsonMode = null,
    bool? SupportsReasoning = null);