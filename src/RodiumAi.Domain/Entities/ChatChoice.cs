namespace RodiumAi.Domain;

public sealed record ChatChoice(int Index, string Content, string? FinishReason = null);