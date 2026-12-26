namespace RodiumAi.Domain;

public sealed record ChatUsage(int PromptTokens, int CompletionTokens, int TotalTokens);