using System.Text.Json;
using RodiumAi.Infrastructure;
using Xunit;

namespace RodiumAi.Infrastructure.UnitTests;

public record W(decimal? V);

public class RodiumAiJsonTests
{
    [Fact]
    public void Deserialize_string_number_null()
    {
        var a = JsonSerializer.Deserialize<W>("{\"v\":\"12450.3\"}", RodiumAiJson.Options);
        Assert.Equal(12450.3m, a!.V);

        var b = JsonSerializer.Deserialize<W>("{\"v\":12450.3}", RodiumAiJson.Options);
        Assert.Equal(12450.3m, b!.V);

        var c = JsonSerializer.Deserialize<W>("{\"v\":null}", RodiumAiJson.Options);
        Assert.Null(c!.V);
    }

    [Fact]
    public void Malformed_string_throws_JsonException()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<W>("{\"v\":\"abc\"}", RodiumAiJson.Options));
    }
}