using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class ModelCatalog(RodiumAiHttpClient http) : IModelCatalog
{
    public async Task<IReadOnlyList<ModelInfo>> ListAsync(CancellationToken cancellationToken = default)
    {
        var response = await http.SendAsync<ModelListResponseDto>(
            HttpMethod.Get, "models", null, cancellationToken).ConfigureAwait(false);

        return (response.Data ?? Array.Empty<ModelDto>())
            .Select(m => new ModelInfo(m.Id, m.RodiumaiProvider?.Name ?? "unknown", m.RodiumaiDisplayName))
            .ToList();
    }
}