using System;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class PricingClient(RodiumAiHttpClient http) : IPricingClient
{
    public async Task<IReadOnlyList<PricingEntry>> GetAsync(string? model = null, CancellationToken cancellationToken = default)
    {
        var path = "pricing";
        if (!string.IsNullOrWhiteSpace(model))
            path += "?model=" + Uri.EscapeDataString(model);

        var response = await http.SendAsync<PricingResponseDto>(
            HttpMethod.Get, path, null, cancellationToken).ConfigureAwait(false);

        return (response.Data ?? Array.Empty<PricingEntryDto>())
            .Select(d => new PricingEntry(
                d.Model ?? string.Empty,
                d.PricingUnit ?? d.RodiumaiPricing?.PricingUnit,
                d.RodiumaiPricing is null ? null : new ModelPricing(
                    d.RodiumaiPricing.PricingUnit,
                    d.RodiumaiPricing.InputPer1M,
                    d.RodiumaiPricing.OutputPer1M,
                    d.RodiumaiPricing.CachedInputPer1M,
                    d.RodiumaiPricing.PerImage,
                    d.RodiumaiPricing.Currency),
                d.Capabilities is null ? null : new ModelCapabilities(
                    d.Capabilities.ContextWindow,
                    d.Capabilities.MaxOutputTokens,
                    d.Capabilities.InputModalities,
                    d.Capabilities.OutputModalities,
                    d.Capabilities.SupportsStreaming,
                    d.Capabilities.SupportsTools,
                    d.Capabilities.SupportsVision,
                    d.Capabilities.SupportsJsonMode,
                    d.Capabilities.SupportsReasoning))).ToList();
    }
}