using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class WalletClient(RodiumAiHttpClient http) : IWalletClient
{
    public async Task<WalletInfo> GetAsync(CancellationToken cancellationToken = default)
    {
        var dto = await http.SendAsync<WalletDto>(
            HttpMethod.Get, "wallet", null, cancellationToken).ConfigureAwait(false);

        return new WalletInfo(
            dto.BalanceRodi ?? 0m,
            dto.TotalRechargedRodi ?? 0m,
            dto.TotalPromotionRodi ?? 0m,
            dto.TotalSpentRodi ?? 0m,
            dto.LowBalanceThreshold ?? 0m,
            dto.UpdatedAt,
            dto.Currency);
    }
}