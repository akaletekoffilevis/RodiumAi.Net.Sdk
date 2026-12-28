using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure.Dtos;

namespace RodiumAi.Infrastructure;

internal sealed class VideoClient(RodiumAiHttpClient http) : IVideoClient
{
    public async Task<VideoResult> GenerateAsync(string model, string prompt, int? durationSeconds = null, string? resolution = null, CancellationToken cancellationToken = default)
    {
        var body = new { model, prompt, duration_seconds = durationSeconds, resolution };
        var dto = await http.SendAsync<VideoResponseDto>(HttpMethod.Post, "videos/generations", body, cancellationToken).ConfigureAwait(false);
        var videos = (dto.Data ?? Array.Empty<VideoDataDto>())
            .Select(d => new GeneratedVideo(d.Url, d.B64Json)).ToList();
        return new VideoResult(dto.Id, videos);
    }
}