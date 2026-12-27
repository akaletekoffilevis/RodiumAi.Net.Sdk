using System.Text.Json;

namespace RodiumAi.Domain;

public sealed record RoutingInfo(
    string? Requested = null,
    string? RouterModel = null,
    string? SelectedModel = null,
    IReadOnlyList<string>? Intent = null,
    string? Reason = null,
    double? Confidence = null,
    IReadOnlyList<string>? Alternates = null,
    bool? FallbackUsed = null,
    int? LatencyRouterMs = null,
    string? ParentRequestId = null,
    string? Strategy = null,
    string? Profile = null)
{
    public static RoutingInfo? FromJson(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object) return null;

        IReadOnlyList<string>? intent = null;
        if (element.TryGetProperty("intent", out var i) && i.ValueKind == JsonValueKind.Array)
            intent = i.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToList();

        IReadOnlyList<string>? alternates = null;
        if (element.TryGetProperty("alternates", out var a) && a.ValueKind == JsonValueKind.Array)
            alternates = a.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).ToList();

        return new RoutingInfo(
            Requested: GetString(element, "requested"),
            RouterModel: GetString(element, "router_model"),
            SelectedModel: GetString(element, "selected_model"),
            Intent: intent,
            Reason: GetString(element, "reason"),
            Confidence: GetDouble(element, "confidence"),
            Alternates: alternates,
            FallbackUsed: GetBool(element, "fallback_used"),
            LatencyRouterMs: GetInt(element, "latency_router_ms"),
            ParentRequestId: GetString(element, "parent_request_id"),
            Strategy: GetString(element, "strategy"),
            Profile: GetString(element, "profile"));
    }

    public static RoutingInfo? FromString(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            return FromJson(doc.RootElement);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? GetString(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;

    private static double? GetDouble(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number ? p.GetDouble() : null;

    private static bool? GetBool(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && (p.ValueKind == JsonValueKind.True || p.ValueKind == JsonValueKind.False) ? p.GetBoolean() : null;

    private static int? GetInt(JsonElement e, string name) =>
        e.TryGetProperty(name, out var p) && p.ValueKind == JsonValueKind.Number && p.TryGetInt32(out var v) ? v : null;
}