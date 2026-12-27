using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

public sealed class ModelsResource(ListModelsUseCase listModels, GetModelUseCase getModel, ListCodingModelsUseCase listCoding)
{
    public Task<IReadOnlyList<ModelInfo>> ListAsync(CancellationToken cancellationToken = default) =>
        listModels.ExecuteAsync(cancellationToken);

    public Task<ModelInfo> GetAsync(string modelId, CancellationToken cancellationToken = default) =>
        getModel.ExecuteAsync(modelId, cancellationToken);

    public Task<IReadOnlyList<ModelInfo>> ListCodingAsync(CancellationToken cancellationToken = default) =>
        listCoding.ExecuteAsync(cancellationToken);
}