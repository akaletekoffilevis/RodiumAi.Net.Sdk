using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class ModelDetailsClient(RodiumAiHttpClient http) : IModelDetailsClient
{
    public async Task<ModelInfo> GetAsync(string modelId, CancellationToken cancellationToken = default)
    {
        var dto = await http.SendAsync<ModelDto>(
            HttpMethod.Get, $"models/{modelId}", null, cancellationToken).ConfigureAwait(false);
        return ModelCatalog.Map(dto);
    }
}