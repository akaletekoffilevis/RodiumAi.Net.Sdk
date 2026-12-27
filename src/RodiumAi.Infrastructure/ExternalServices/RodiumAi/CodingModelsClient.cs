using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class CodingModelsClient(RodiumAiHttpClient http) : ICodingModelsClient
{
    public async Task<IReadOnlyList<ModelInfo>> ListAsync(CancellationToken cancellationToken = default)
    {
        var response = await http.SendAsync<ModelListResponseDto>(
            HttpMethod.Get, "models/coding", null, cancellationToken).ConfigureAwait(false);

        return (response.Data ?? Array.Empty<ModelDto>())
            .Select(ModelCatalog.Map).ToList();
    }
}