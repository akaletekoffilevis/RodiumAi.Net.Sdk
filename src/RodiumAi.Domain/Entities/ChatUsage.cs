namespace RodiumAi.Domain;

/// <summary>Token usage for a chat completion.</summary>
public sealed record ChatUsage(
    int PromptTokens,
    int CompletionTokens,
    int TotalTokens,
    int CachedPromptTokens = 0,
    int ReasoningTokens = 0);