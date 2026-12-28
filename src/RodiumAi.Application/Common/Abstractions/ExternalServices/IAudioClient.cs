namespace RodiumAi.Application;

using RodiumAi.Domain;

public interface IAudioClient
{
    Task<TranscriptionResult> TranscribeAsync(string model, byte[] file, string fileName, CancellationToken cancellationToken = default);
    Task<byte[]> SpeechAsync(string model, string input, string? voice = null, string? format = null, CancellationToken cancellationToken = default);
}