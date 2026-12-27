using System.Text.Json;
using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure.Dtos;

internal sealed record ProviderDto(
    [property: JsonPropertyName("name")] string? Name,
    [property: JsonPropertyName("slug")] string? Slug,
    [property: JsonPropertyName("sort_order")] int? SortOrder = null);

internal sealed record ModelPricingDto(
    [property: JsonPropertyName("pricing_unit")] string? PricingUnit = null,
    [property: JsonPropertyName("input_per_1m")] decimal? InputPer1M = null,
    [property: JsonPropertyName("output_per_1m")] decimal? OutputPer1M = null,
    [property: JsonPropertyName("cached_input_per_1m")] decimal? CachedInputPer1M = null,
    [property: JsonPropertyName("per_image")] decimal? PerImage = null,
    [property: JsonPropertyName("currency")] string? Currency = null);

internal sealed record ModelCapabilitiesDto(
    [property: JsonPropertyName("context_window")] int? ContextWindow = null,
    [property: JsonPropertyName("max_output_tokens")] int? MaxOutputTokens = null,
    [property: JsonPropertyName("input_modalities")] IReadOnlyList<string>? InputModalities = null,
    [property: JsonPropertyName("output_modalities")] IReadOnlyList<string>? OutputModalities = null,
    [property: JsonPropertyName("supports_streaming")] bool? SupportsStreaming = null,
    [property: JsonPropertyName("supports_tools")] bool? SupportsTools = null,
    [property: JsonPropertyName("supports_vision")] bool? SupportsVision = null,
    [property: JsonPropertyName("supports_json_mode")] bool? SupportsJsonMode = null,
    [property: JsonPropertyName("supports_reasoning")] bool? SupportsReasoning = null);

internal sealed record ModelTierDto(
    [property: JsonPropertyName("speed")] string? Speed = null,
    [property: JsonPropertyName("quality")] string? Quality = null);

internal sealed record ModelRateLimitsDto(
    [property: JsonPropertyName("rpm")] int? Rpm = null,
    [property: JsonPropertyName("tpm")] int? Tpm = null,
    [property: JsonPropertyName("rpd")] int? Rpd = null);

internal sealed record ModelDto(
    [property: JsonPropertyName("id")] string Id,
    [property: JsonPropertyName("object")] string? Object = null,
    [property: JsonPropertyName("created")] long? Created = null,
    [property: JsonPropertyName("owned_by")] string? OwnedBy = null,
    [property: JsonPropertyName("rodiumai_provider")] ProviderDto? RodiumaiProvider = null,
    [property: JsonPropertyName("rodiumai_display_name")] string? RodiumaiDisplayName = null,
    [property: JsonPropertyName("rodiumai_description")] string? RodiumaiDescription = null,
    [property: JsonPropertyName("rodiumai_sort_order")] int? RodiumaiSortOrder = null,
    [property: JsonPropertyName("rodiumai_pricing")] ModelPricingDto? RodiumaiPricing = null,
    [property: JsonPropertyName("rodiumai_capabilities")] ModelCapabilitiesDto? RodiumaiCapabilities = null,
    [property: JsonPropertyName("rodiumai_tier")] ModelTierDto? RodiumaiTier = null,
    [property: JsonPropertyName("rodiumai_status")] string? RodiumaiStatus = null,
    [property: JsonPropertyName("rodiumai_unavailable_message")] string? RodiumaiUnavailableMessage = null,
    [property: JsonPropertyName("rodiumai_rate_limits")] ModelRateLimitsDto? RodiumaiRateLimits = null,
    [property: JsonPropertyName("rodiumai_kind")] string? RodiumaiKind = null,
    [property: JsonPropertyName("rodiumai_profile")] string? RodiumaiProfile = null);

internal sealed record ModelListResponseDto(
    [property: JsonPropertyName("data")] IReadOnlyList<ModelDto>? Data);

internal sealed record WalletDto(
    [property: JsonPropertyName("object")] string? Object = null,
    [property: JsonPropertyName("balance_rodi")] decimal? BalanceRodi = null,
    [property: JsonPropertyName("total_recharged_rodi")] decimal? TotalRechargedRodi = null,
    [property: JsonPropertyName("total_promotion_rodi")] decimal? TotalPromotionRodi = null,
    [property: JsonPropertyName("total_spent_rodi")] decimal? TotalSpentRodi = null,
    [property: JsonPropertyName("low_balance_threshold")] decimal? LowBalanceThreshold = null,
    [property: JsonPropertyName("updated_at")] DateTimeOffset? UpdatedAt = null,
    [property: JsonPropertyName("currency")] string? Currency = null);

internal sealed record PricingEntryDto(
    [property: JsonPropertyName("model")] string? Model = null,
    [property: JsonPropertyName("pricing_unit")] string? PricingUnit = null,
    [property: JsonPropertyName("rodiumai_pricing")] ModelPricingDto? RodiumaiPricing = null,
    [property: JsonPropertyName("capabilities")] ModelCapabilitiesDto? Capabilities = null);

internal sealed record PricingResponseDto(
    [property: JsonPropertyName("object")] string? Object = null,
    [property: JsonPropertyName("data")] IReadOnlyList<PricingEntryDto>? Data = null,
    [property: JsonPropertyName("currency")] string? Currency = null);