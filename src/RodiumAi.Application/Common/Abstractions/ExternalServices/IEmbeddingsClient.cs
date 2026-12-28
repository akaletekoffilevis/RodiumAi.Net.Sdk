namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IEmbeddingsClient
{
    Task<EmbeddingResult> CreateAsync(string model, IReadOnlyList<string> input, int? dimensions = null, CancellationToken cancellationToken = default);
}