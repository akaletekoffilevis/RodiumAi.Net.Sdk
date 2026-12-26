namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class ListModelsUseCase(IModelCatalog catalog)
{
    public Task<IReadOnlyList<ModelInfo>> ExecuteAsync(CancellationToken cancellationToken = default) =>
        catalog.ListAsync(cancellationToken);
}