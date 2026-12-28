namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IImagesClient
{
    Task<ImageResult> GenerateAsync(string model, string prompt, int? n = null, string? size = null, string? quality = null, string? aspectRatio = null, CancellationToken cancellationToken = default);
}