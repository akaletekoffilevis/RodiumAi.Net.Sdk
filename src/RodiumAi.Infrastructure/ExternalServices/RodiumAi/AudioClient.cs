using System.Net.Http.Headers;
using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Infrastructure;

internal sealed class AudioClient(HttpClient httpClient, RodiumAiOptions options) : IAudioClient
{
    private readonly HttpClient _http = httpClient;
    private readonly RodiumAiOptions _options = options;

    public async Task<TranscriptionResult> TranscribeAsync(string model, byte[] file, string fileName, CancellationToken cancellationToken = default)
    {
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(model), "model");
        var fileContent = new ByteArrayContent(file);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(fileContent, "file", fileName);

        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_options.BaseUrl.TrimEnd('/') + "/audio/transcriptions"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ResolveApiKey());
        request.Content = content;

        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        using var doc = System.Text.Json.JsonDocument.Parse(json);
        var text = doc.RootElement.TryGetProperty("text", out var t) ? t.GetString() ?? string.Empty : string.Empty;
        return new TranscriptionResult(text);
    }

    public async Task<byte[]> SpeechAsync(string model, string input, string? voice = null, string? format = null, CancellationToken cancellationToken = default)
    {
        var body = new { model, input, voice, response_format = format };
        var json = System.Text.Json.JsonSerializer.Serialize(body, RodiumAiJson.Options);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_options.BaseUrl.TrimEnd('/') + "/audio/speech"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.ResolveApiKey());
        request.Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");

        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(cancellationToken).ConfigureAwait(false);
    }
}