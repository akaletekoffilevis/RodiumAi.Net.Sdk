using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RodiumAi.Infrastructure;

public sealed class FlexibleDecimalConverter : JsonConverter<decimal?>
{
    public override decimal? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        switch (reader.TokenType)
        {
            case JsonTokenType.Null:
                return null;
            case JsonTokenType.Number:
                return reader.GetDecimal();
            case JsonTokenType.String:
                var s = reader.GetString();
                if (s is null)
                {
                    return null;
                }
                if (decimal.TryParse(s, NumberStyles.Number, CultureInfo.InvariantCulture, out var value))
                {
                    return value;
                }
                throw new JsonException($"Invalid decimal value '{s}'.");
            default:
                throw new JsonException($"Unexpected token {reader.TokenType} when reading decimal.");
        }
    }

    public override void Write(Utf8JsonWriter writer, decimal? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
        }
        else
        {
            writer.WriteNumberValue(value.Value);
        }
    }
}