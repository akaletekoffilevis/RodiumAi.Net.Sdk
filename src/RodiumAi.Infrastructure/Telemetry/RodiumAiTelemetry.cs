using System.Diagnostics;
using System.Diagnostics.Metrics;

namespace RodiumAi.Infrastructure;

internal static class RodiumAiTelemetry
{
    public static readonly ActivitySource ActivitySource = new("RodiumAi.Sdk", "0.6.0");
    public static readonly Meter Meter = new("RodiumAi.Sdk", "0.6.0");

    public static readonly Counter<long> RequestCounter = Meter.CreateCounter<long>("rodiumai.requests", "requests", "Number of API requests");
    public static readonly Counter<long> ErrorCounter = Meter.CreateCounter<long>("rodiumai.errors", "errors", "Number of API errors");
    public static readonly Histogram<double> RequestDuration = Meter.CreateHistogram<double>("rodiumai.request.duration", "ms", "Request duration in milliseconds");
    public static readonly Counter<long> TokenCounter = Meter.CreateCounter<long>("rodiumai.tokens", "tokens", "Number of tokens consumed");
}