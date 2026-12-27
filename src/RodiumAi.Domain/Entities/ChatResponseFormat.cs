using System.Text.Json;

namespace RodiumAi.Domain;

public sealed record ChatResponseFormat(string Type, JsonElement? JsonSchema = null);