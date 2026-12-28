namespace RodiumAi.Domain;

public sealed record ChatUsage(
    int PromptTokens,
    int CompletionTokens,
    int TotalTokens,
    int CachedPromptTokens = 0,
    int ReasoningTokens = 0);