namespace RodiumAi.Application;

using RodiumAi.Domain;

public sealed class TranscribeUseCase(IAudioClient client)
{
    public Task<TranscriptionResult> ExecuteAsync(string model, byte[] file, string fileName, CancellationToken cancellationToken = default) =>
        client.TranscribeAsync(model, file, fileName, cancellationToken);
}

public sealed class SpeechUseCase(IAudioClient client)
{
    public Task<byte[]> ExecuteAsync(string model, string input, string? voice = null, string? format = null, CancellationToken cancellationToken = default) =>
        client.SpeechAsync(model, input, voice, format, cancellationToken);
}