using Microsoft.Extensions.DependencyInjection;
using RodiumAi.Application;
using RodiumAi.Sdk;
using Xunit;

namespace RodiumAi.Sdk.UnitTests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddRodiumAi_throws_when_api_key_missing()
    {
        Environment.SetEnvironmentVariable("RODIUMAI_API_KEY", null);
        try
        {
            var services = new ServiceCollection();
            Assert.Throws<InvalidOperationException>(() => services.AddRodiumAi());
        }
        finally
        {
            Environment.SetEnvironmentVariable("RODIUMAI_API_KEY", null);
        }
    }

    [Fact]
    public void AddRodiumAi_resolves_client_and_uses_configured_options()
    {
        var services = new ServiceCollection();
        services.AddRodiumAi(o => o.ApiKey = "rd_sk_test");
        var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<RodiumAiClient>();
        Assert.NotNull(client);
        var options = provider.GetRequiredService<RodiumAiOptions>();
        Assert.Equal("rd_sk_test", options.ApiKey);
        Assert.Equal("https://api.rodiumai.io/v1", options.BaseUrl);
        Assert.Equal("openai/gpt-4o", options.DefaultModel);
        Assert.Equal(TimeSpan.FromSeconds(60), options.Timeout);
        Assert.Equal(2, options.MaxRetries);
        Assert.Equal(TimeSpan.FromSeconds(1), options.RetryBaseDelay);
        Assert.Equal(TimeSpan.FromSeconds(60), options.RetryMaxDelay);
    }

    [Fact]
    public async Task AddRodiumAi_supports_streaming_through_configured_http_client()
    {
        var sse = "data: {\"id\":\"c1\",\"choices\":[{\"index\":0,\"delta\":{\"content\":\"Hi\"}}]}\ndata: [DONE]\n";
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(sse, System.Text.Encoding.UTF8,
                System.Net.Http.Headers.MediaTypeHeaderValue.Parse("text/event-stream")),
        });

        var services = new ServiceCollection();
        services.AddRodiumAi(o =>
        {
            o.ApiKey = "rd_sk_test";
            o.MaxRetries = 0;
        });
        services.AddHttpClient("RodiumAiHttpClient")
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        var client = services.BuildServiceProvider().GetRequiredService<RodiumAiClient>();

        var chunks = new List<RodiumAi.Domain.ChatCompletionChunk>();
        await foreach (var chunk in client.Chat.CompleteStreamAsync("Hello"))
            chunks.Add(chunk);

        Assert.Single(chunks);
        Assert.Equal("Hi", chunks[0].Content);
        Assert.Contains("\"stream\":true", handler.LastRequestBody);
    }
}
