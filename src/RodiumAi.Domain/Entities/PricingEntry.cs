using System.Text.Json;

namespace RodiumAi.Domain;

public sealed record PricingEntry(
    string Model,
    string? PricingUnit = null,
    ModelPricing? Pricing = null,
    ModelCapabilities? Capabilities = null);