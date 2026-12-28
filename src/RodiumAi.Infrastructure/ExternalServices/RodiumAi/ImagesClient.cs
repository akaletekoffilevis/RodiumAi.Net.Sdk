using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class ImagesClient(RodiumAiHttpClient http) : IImagesClient
{
    public async Task<ImageResult> GenerateAsync(string model, string prompt, int? n = null, string? size = null, string? quality = null, string? aspectRatio = null, CancellationToken cancellationToken = default)
    {
        var body = new { model, prompt, n, size, quality, aspect_ratio = aspectRatio };
        var dto = await http.SendAsync<ImageResponseDto>(HttpMethod.Post, "images/generations", body, cancellationToken).ConfigureAwait(false);
        var images = (dto.Data ?? Array.Empty<ImageDataDto>())
            .Select(d => new GeneratedImage(d.Url, d.B64Json, d.RevisedPrompt)).ToList();
        return new ImageResult(dto.Created?.ToString(), images);
    }
}