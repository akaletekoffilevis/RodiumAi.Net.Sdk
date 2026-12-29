namespace RodiumAi.Sdk;

using Microsoft.Extensions.Logging;

public sealed class RodiumAILogger
{
    private readonly ILogger? _logger;
    public string? LogLevel { get; }

    public RodiumAILogger(string? logLevel = null, ILogger? logger = null)
    {
        LogLevel = logLevel;
        _logger = logger;
    }

    public void Log(string level, string message)
    {
        if (_logger is not null)
        {
            _logger.LogDebug("{Level}: {Message}", level, message);
            return;
        }
        if (LogLevel is null) return;
        Console.WriteLine($"[{level}] {message}");
    }

    public void LogAlert(string code, string message, object? context = null)
    {
        Log("ALERT", $"{code}: {message} {context}");
    }
}