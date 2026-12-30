using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

/// <summary>Image generation resource.</summary>
public sealed class ImagesResource(GenerateImageUseCase generate)
{
    public Task<ImageResult> GenerateAsync(string model, string prompt, int? n = null, string? size = null, string? quality = null, string? aspectRatio = null, CancellationToken cancellationToken = default) =>
        generate.ExecuteAsync(model, prompt, n, size, quality, aspectRatio, cancellationToken);
}