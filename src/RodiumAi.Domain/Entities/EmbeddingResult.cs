namespace RodiumAi.Domain;

public sealed record EmbeddingResult(string Model, IReadOnlyList<Embedding> Embeddings, ChatUsage? Usage = null);