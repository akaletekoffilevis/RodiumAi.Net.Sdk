namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class ListCodingModelsUseCase(ICodingModelsClient client)
{
    public Task<IReadOnlyList<ModelInfo>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        client.ListAsync(cancellationToken);
}