using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

/// <summary>Audio resource (transcription and speech).</summary>
public sealed class AudioResource(TranscribeUseCase transcribe, SpeechUseCase speech)
{
    public Task<TranscriptionResult> TranscribeAsync(string model, byte[] file, string fileName, CancellationToken cancellationToken = default) =>
        transcribe.ExecuteAsync(model, file, fileName, cancellationToken);

    public Task<byte[]> SpeechAsync(string model, string input, string? voice = null, string? format = null, CancellationToken cancellationToken = default) =>
        speech.ExecuteAsync(model, input, voice, format, cancellationToken);
}