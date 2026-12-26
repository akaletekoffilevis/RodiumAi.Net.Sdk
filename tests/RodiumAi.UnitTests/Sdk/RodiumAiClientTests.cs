using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Sdk;
using RodiumAi.UnitTests.Infrastructure;
using Xunit;

namespace RodiumAi.UnitTests.Sdk;

public class RodiumAiClientTests
{
    private static RodiumAiOptions Options(string? key = "rd_sk_test") => new() { ApiKey = key, BaseUrl = "https://api.rodiumai.io/v1" };

    [Fact]
    public void Client_throws_when_api_key_missing()
    {
        Environment.SetEnvironmentVariable("RODIUMAI_API_KEY", null);
        Assert.Throws<InvalidOperationException>(() => new RodiumAiClient());
    }

    [Fact]
    public void Api_key_never_leaks_and_rejects_injection()
    {
        var client = new RodiumAiClient(Options("rd_sk_super_secret"));
        var json = JsonSerializer.Serialize(client);
        Assert.DoesNotContain("rd_sk_super_secret", json);
        Assert.DoesNotContain("rd_sk_super_secret", client.ToString());

        Assert.Throws<InvalidOperationException>(() => new RodiumAiClient(Options("rd_sk_a\r\nX: y")));
        Assert.Throws<InvalidOperationException>(() => new RodiumAiClient(Options("rd_sk_a\0b")));
        Assert.Throws<InvalidOperationException>(() => new RodiumAiClient(new RodiumAiOptions { ApiKey = "rd_sk_test", BaseUrl = "http://api.rodiumai.io/v1" }));
    }

    [Fact]
    public async Task Client_Chat_CompleteAsync_and_Models_ListAsync_work_end_to_end()
    {
        var handler = new StubHttpMessageHandler(req =>
        {
            if (req.Method == HttpMethod.Post)
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("{\"id\":\"1\",\"model\":\"openai/gpt-4o\",\"choices\":[{\"index\":0,\"message\":{\"role\":\"assistant\",\"content\":\"Bonjour\"},\"finish_reason\":\"stop\"}],\"usage\":{\"prompt_tokens\":1,\"completion_tokens\":2,\"total_tokens\":3}}", Encoding.UTF8, "application/json"),
                };
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{\"object\":\"list\",\"data\":[{\"id\":\"openai/gpt-4o\",\"rodiumai_provider\":{\"name\":\"OpenAI\"}}]}", Encoding.UTF8, "application/json"),
            };
        });
        using var client = new RodiumAiClient(new HttpClient(handler), Options());
        var chat = await client.Chat.CompleteAsync("Bonjour");
        Assert.Equal("Bonjour", chat.Content);

        var models = await client.Models.ListAsync();
        Assert.Single(models);
        Assert.Equal("OpenAI", models[0].Provider);
    }
}