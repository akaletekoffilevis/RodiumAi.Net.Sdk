using System.Net.Http;
using RodiumAi.Domain;

namespace RodiumAi.Application;

/// <summary>Configuration options for the RodiumAI SDK.</summary>
public sealed class RodiumAiOptions
{
    private string? _baseUrl;
    private string? _defaultModel;

    public string? ApiKey { get; set; }

    public string BaseUrl
    {
        get => _baseUrl ?? Environment.GetEnvironmentVariable("RODIUMAI_BASE_URL") ?? "https://api.rodiumai.io/v1";
        set => _baseUrl = value;
    }

    public string DefaultModel
    {
        get => _defaultModel ?? Environment.GetEnvironmentVariable("RODIUMAI_DEFAULT_MODEL") ?? "openai/gpt-4o";
        set => _defaultModel = value;
    }

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(60);

    public HttpMessageHandler? HttpMessageHandler { get; set; }

    public TimeSpan StreamTimeout { get; set; } = TimeSpan.FromMinutes(10);

    public string? LogLevel { get; set; }

    public Microsoft.Extensions.Logging.ILogger? Logger { get; set; }

    public int MaxRetries { get; set; } = 2;

    public TimeSpan RetryBaseDelay { get; set; } = TimeSpan.FromSeconds(1);

    public TimeSpan RetryMaxDelay { get; set; } = TimeSpan.FromSeconds(60);

    public string? ResolveApiKey() => ApiKey ?? Environment.GetEnvironmentVariable("RODIUMAI_API_KEY");

    public void Validate()
    {
        var key = ResolveApiKey();
        if (string.IsNullOrWhiteSpace(key))
            throw new InvalidOperationException("La cle API RodiumAI est requise (option ApiKey ou variable RODIUMAI_API_KEY).");
        if (key!.Contains('\r') || key.Contains('\n') || key.Contains('\0'))
            throw new InvalidOperationException("La cle API contient des caracteres invalides.");

        if (!Uri.TryCreate(BaseUrl, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && !(uri.Host == "localhost")))
            throw new InvalidOperationException("BaseUrl doit etre une URL HTTPS (http://localhost autorise).");

        if (Timeout <= TimeSpan.Zero)
            throw new InvalidOperationException("Timeout doit etre strictement positif.");

        if (StreamTimeout <= TimeSpan.Zero)
            throw new InvalidOperationException("StreamTimeout doit etre strictement positif.");

        if (MaxRetries < 0)
            throw new InvalidOperationException("MaxRetries ne peut pas etre negatif.");
        if (MaxRetries > 5)
            throw new InvalidOperationException("MaxRetries ne peut pas depasser 5.");
        if (RetryBaseDelay <= TimeSpan.Zero)
            throw new InvalidOperationException("RetryBaseDelay doit etre strictement positif.");
        if (RetryMaxDelay < RetryBaseDelay)
            throw new InvalidOperationException("RetryMaxDelay doit etre superieur ou egal a RetryBaseDelay.");
    }
}