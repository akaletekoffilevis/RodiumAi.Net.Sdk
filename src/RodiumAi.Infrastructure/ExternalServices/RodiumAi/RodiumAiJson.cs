using System.Text.Json;
using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure;

internal static class RodiumAiJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower), new FlexibleDecimalConverter() },
    };
}