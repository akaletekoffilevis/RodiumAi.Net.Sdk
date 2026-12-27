namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IModelDetailsClient
{
    Task<ModelInfo> GetAsync(string modelId, CancellationToken cancellationToken = default);
}