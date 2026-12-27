namespace RodiumAi.Domain;

public sealed record ModelInfo(
    string Id,
    string Provider,
    string? DisplayName = null,
    string? Object = null,
    long? Created = null,
    string? OwnedBy = null,
    string? ProviderSlug = null,
    string? Description = null,
    int? SortOrder = null,
    ModelPricing? Pricing = null,
    ModelCapabilities? Capabilities = null,
    ModelTier? Tier = null,
    string? Status = null,
    string? UnavailableMessage = null,
    ModelRateLimits? RateLimits = null,
    string? Kind = null,
    string? Profile = null);