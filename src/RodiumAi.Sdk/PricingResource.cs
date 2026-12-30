using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

/// <summary>Pricing resource.</summary>
public sealed class PricingResource(GetPricingUseCase getPricing)
{
    public Task<IReadOnlyList<PricingEntry>> GetAsync(string? model = null, CancellationToken cancellationToken = default) =>
        getPricing.ExecuteAsync(model, cancellationToken);
}