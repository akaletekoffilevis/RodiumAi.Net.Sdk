namespace RodiumAi.Sdk;

public sealed class RodiumAILogger
{
    public string? LogLevel { get; }

    public RodiumAILogger(string? logLevel = null)
    {
        LogLevel = logLevel;
    }

    public void Log(string level, string message)
    {
        if (LogLevel is null) return;
        Console.WriteLine($"[{level}] {message}");
    }

    public void LogAlert(string code, string message, object? context = null)
    {
        Log("ALERT", $"{code}: {message} {context}");
    }
}