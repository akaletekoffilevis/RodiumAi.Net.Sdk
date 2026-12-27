namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IPricingClient
{
    Task<IReadOnlyList<PricingEntry>> GetAsync(string? model = null, CancellationToken cancellationToken = default);
}