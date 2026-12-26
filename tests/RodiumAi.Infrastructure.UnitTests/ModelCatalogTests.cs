using System.Net;
using System.Net.Http;
using System.Text;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure;
using Xunit;

namespace RodiumAi.Infrastructure.UnitTests;

public class ModelCatalogTests
{
    private static RodiumAiOptions Options() => new() { ApiKey = "rd_sk_test", BaseUrl = "https://api.rodiumai.io/v1" };

    [Fact]
    public async Task ListAsync_maps_models_and_provider()
    {
        var body = "{\"object\":\"list\",\"data\":[{\"id\":\"openai/gpt-4o\",\"rodiumai_provider\":{\"name\":\"OpenAI\",\"slug\":\"openai\"},\"rodiumai_display_name\":\"GPT-4o\"}]}";
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var catalog = new ModelCatalog(http);
        var models = await catalog.ListAsync();
        Assert.Single(models);
        Assert.Equal("openai/gpt-4o", models[0].Id);
        Assert.Equal("OpenAI", models[0].Provider);
        Assert.Equal("GPT-4o", models[0].DisplayName);
    }

    [Fact]
    public async Task ListAsync_uses_unknown_when_provider_missing()
    {
        var body = "{\"object\":\"list\",\"data\":[{\"id\":\"deepseek/deepseek-v3.2\"}]}";
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        });
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var catalog = new ModelCatalog(http);
        var models = await catalog.ListAsync();
        Assert.Equal("unknown", models[0].Provider);
    }
}
