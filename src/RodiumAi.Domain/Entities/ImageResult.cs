namespace RodiumAi.Domain;

public sealed record ImageResult(string? Created = null, IReadOnlyList<GeneratedImage>? Images = null);