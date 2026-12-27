using System.Text.Json;

namespace RodiumAi.Domain;

public sealed record ChatTool(string Name, string? Description = null, JsonElement? Parameters = null);