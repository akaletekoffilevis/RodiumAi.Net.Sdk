using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class EmbeddingsClient(RodiumAiHttpClient http) : IEmbeddingsClient
{
    public async Task<EmbeddingResult> CreateAsync(string model, IReadOnlyList<string> input, int? dimensions = null, CancellationToken cancellationToken = default)
    {
        var body = new { model, input, dimensions };
        var dto = await http.SendAsync<EmbeddingResponseDto>(HttpMethod.Post, "embeddings", body, cancellationToken).ConfigureAwait(false);
        var embeddings = (dto.Data ?? Array.Empty<EmbeddingDto>())
            .Select(e => new Embedding(e.Index, e.Embedding ?? Array.Empty<double>())).ToList();
        var usage = dto.Usage is null ? null : new ChatUsage(dto.Usage.PromptTokens, dto.Usage.CompletionTokens, dto.Usage.TotalTokens);
        return new EmbeddingResult(dto.Model ?? model, embeddings, usage);
    }
}