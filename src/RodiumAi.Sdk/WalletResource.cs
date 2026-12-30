using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

/// <summary>Wallet resource.</summary>
public sealed class WalletResource(GetWalletUseCase getWallet)
{
    public Task<WalletInfo> GetAsync(CancellationToken cancellationToken = default) =>
        getWallet.ExecuteAsync(cancellationToken);
}