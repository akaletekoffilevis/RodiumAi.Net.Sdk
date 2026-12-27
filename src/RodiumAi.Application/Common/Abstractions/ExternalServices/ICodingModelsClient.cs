namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface ICodingModelsClient
{
    Task<IReadOnlyList<ModelInfo>> ListAsync(CancellationToken cancellationToken = default);
}