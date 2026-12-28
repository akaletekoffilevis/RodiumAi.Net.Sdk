namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class GenerateImageUseCase(IImagesClient client)
{
    public Task<ImageResult> ExecuteAsync(string model, string prompt, int? n = null, string? size = null, string? quality = null, string? aspectRatio = null, CancellationToken cancellationToken = default) =>
        client.GenerateAsync(model, prompt, n, size, quality, aspectRatio, cancellationToken);
}