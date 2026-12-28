namespace RodiumAi.Domain;

public sealed record Embedding(int Index, IReadOnlyList<double> Values);