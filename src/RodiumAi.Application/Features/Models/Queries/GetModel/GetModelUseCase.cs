namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class GetModelUseCase(IModelDetailsClient client)
{
    public Task<ModelInfo> ExecuteAsync(string modelId, CancellationToken cancellationToken = default) =>
        client.GetAsync(modelId, cancellationToken);
}