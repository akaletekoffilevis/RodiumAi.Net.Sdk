namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IVideoClient
{
    Task<VideoResult> GenerateAsync(string model, string prompt, int? durationSeconds = null, string? resolution = null, CancellationToken cancellationToken = default);
}