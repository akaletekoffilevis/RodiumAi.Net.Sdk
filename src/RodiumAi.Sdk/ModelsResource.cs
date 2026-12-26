using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

public sealed class ModelsResource(ListModelsUseCase listModels)
{
    public Task<IReadOnlyList<ModelInfo>> ListAsync(CancellationToken cancellationToken = default) =>
        listModels.ExecuteAsync(cancellationToken);
}