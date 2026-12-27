namespace RodiumAi.Domain;

public sealed record ModelPricing(
    string? PricingUnit = null,
    decimal? InputPer1M = null,
    decimal? OutputPer1M = null,
    decimal? CachedInputPer1M = null,
    decimal? PerImage = null,
    string? Currency = null);