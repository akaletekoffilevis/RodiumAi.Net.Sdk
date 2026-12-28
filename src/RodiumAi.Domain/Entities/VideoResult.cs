namespace RodiumAi.Domain;

public sealed record VideoResult(string? Id = null, IReadOnlyList<GeneratedVideo>? Videos = null);