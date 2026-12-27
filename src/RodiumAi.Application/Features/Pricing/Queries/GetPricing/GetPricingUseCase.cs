namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class GetPricingUseCase(IPricingClient client)
{
    public Task<IReadOnlyList<PricingEntry>> ExecuteAsync(string? model = null, CancellationToken cancellationToken = default) =>
        client.GetAsync(model, cancellationToken);
}