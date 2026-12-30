using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

/// <summary>Video generation resource.</summary>
public sealed class VideoResource(GenerateVideoUseCase generate)
{
    public Task<VideoResult> GenerateAsync(string model, string prompt, int? durationSeconds = null, string? resolution = null, CancellationToken cancellationToken = default) =>
        generate.ExecuteAsync(model, prompt, durationSeconds, resolution, cancellationToken);
}