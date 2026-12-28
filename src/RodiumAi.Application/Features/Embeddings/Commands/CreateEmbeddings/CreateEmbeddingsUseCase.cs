namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class CreateEmbeddingsUseCase(IEmbeddingsClient client)
{
    public Task<EmbeddingResult> ExecuteAsync(string model, IReadOnlyList<string> input, int? dimensions = null, CancellationToken cancellationToken = default) =>
        client.CreateAsync(model, input, dimensions, cancellationToken);
}