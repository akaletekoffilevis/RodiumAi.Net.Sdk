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
            .Select(Map).ToList();
    }

    internal static ModelInfo Map(ModelDto m) => new(
        m.Id,
        m.RodiumaiProvider?.Name ?? "unknown",
        m.RodiumaiDisplayName,
        m.Object,
        m.Created,
        m.OwnedBy,
        m.RodiumaiProvider?.Slug,
        m.RodiumaiDescription,
        m.RodiumaiSortOrder,
        m.RodiumaiPricing is null ? null : new ModelPricing(
            m.RodiumaiPricing.PricingUnit,
            m.RodiumaiPricing.InputPer1M,
            m.RodiumaiPricing.OutputPer1M,
            m.RodiumaiPricing.CachedInputPer1M,
            m.RodiumaiPricing.PerImage,
            m.RodiumaiPricing.Currency),
        m.RodiumaiCapabilities is null ? null : new ModelCapabilities(
            m.RodiumaiCapabilities.ContextWindow,
            m.RodiumaiCapabilities.MaxOutputTokens,
            m.RodiumaiCapabilities.InputModalities,
            m.RodiumaiCapabilities.OutputModalities,
            m.RodiumaiCapabilities.SupportsStreaming,
            m.RodiumaiCapabilities.SupportsTools,
            m.RodiumaiCapabilities.SupportsVision,
            m.RodiumaiCapabilities.SupportsJsonMode,
            m.RodiumaiCapabilities.SupportsReasoning),
        m.RodiumaiTier is null ? null : new ModelTier(m.RodiumaiTier.Speed, m.RodiumaiTier.Quality),
        m.RodiumaiStatus,
        m.RodiumaiUnavailableMessage,
        m.RodiumaiRateLimits is null ? null : new ModelRateLimits(
            m.RodiumaiRateLimits.Rpm,
            m.RodiumaiRateLimits.Tpm,
            m.RodiumaiRateLimits.Rpd),
        m.RodiumaiKind,
        m.RodiumaiProfile);
}