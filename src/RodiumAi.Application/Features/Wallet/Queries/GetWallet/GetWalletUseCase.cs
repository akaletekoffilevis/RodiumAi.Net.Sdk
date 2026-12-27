namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class GetWalletUseCase(IWalletClient client)
{
    public Task<WalletInfo> ExecuteAsync(CancellationToken cancellationToken = default) =>
        client.GetAsync(cancellationToken);
}