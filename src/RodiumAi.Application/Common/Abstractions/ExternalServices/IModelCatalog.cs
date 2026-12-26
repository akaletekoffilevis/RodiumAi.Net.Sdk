namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IModelCatalog
{
    Task<IReadOnlyList<ModelInfo>> ListAsync(CancellationToken cancellationToken = default);
}