namespace RodiumAi.Domain;

public sealed record WalletInfo(
    decimal BalanceRodi,
    decimal TotalRechargedRodi = 0m,
    decimal TotalPromotionRodi = 0m,
    decimal TotalSpentRodi = 0m,
    decimal LowBalanceThreshold = 0m,
    DateTimeOffset? UpdatedAt = null,
    string? Currency = null);