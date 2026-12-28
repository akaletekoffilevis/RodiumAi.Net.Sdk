namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class GenerateVideoUseCase(IVideoClient client)
{
    public Task<VideoResult> ExecuteAsync(string model, string prompt, int? durationSeconds = null, string? resolution = null, CancellationToken cancellationToken = default) =>
        client.GenerateAsync(model, prompt, durationSeconds, resolution, cancellationToken);
}