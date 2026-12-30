using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

/// <summary>Embeddings resource.</summary>
public sealed class EmbeddingsResource(CreateEmbeddingsUseCase create)
{
    public Task<EmbeddingResult> CreateAsync(string model, IReadOnlyList<string> input, int? dimensions = null, CancellationToken cancellationToken = default) =>
        create.ExecuteAsync(model, input, dimensions, cancellationToken);
}