namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IWalletClient
{
    Task<WalletInfo> GetAsync(CancellationToken cancellationToken = default);
}