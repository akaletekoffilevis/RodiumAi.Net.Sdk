namespace RodiumAi.Domain;

public sealed record AnthropicUsage(int InputTokens, int OutputTokens, int? CacheCreationInputTokens = null, int? CacheReadInputTokens = null);