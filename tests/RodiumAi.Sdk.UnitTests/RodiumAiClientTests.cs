using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Sdk;

using Xunit;

namespace RodiumAi.Sdk.UnitTests;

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

    [Fact]
    public async Task Client_Chat_CompleteStreamAsync_yields_chunks_including_final_usage()
    {
        var sse = string.Join("\n",
            "data: {\"id\":\"c1\",\"choices\":[{\"index\":0,\"delta\":{\"content\":\"Hel\"},\"finish_reason\":null}]}",
            "data: {\"id\":\"c1\",\"choices\":[{\"index\":0,\"delta\":{\"content\":\"lo\"},\"finish_reason\":\"stop\"}]}",
            "data: {\"id\":\"c1\",\"choices\":[],\"usage\":{\"prompt_tokens\":2,\"completion_tokens\":2,\"total_tokens\":4}}",
            "data: [DONE]",
            "");
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(sse, Encoding.UTF8, MediaTypeHeaderValue.Parse("text/event-stream")),
        });
        using var client = new RodiumAiClient(new HttpClient(handler), Options());

        var chunks = new List<ChatCompletionChunk>();
        await foreach (var chunk in client.Chat.CompleteStreamAsync("Hi"))
            chunks.Add(chunk);

        Assert.Equal(3, chunks.Count);
        Assert.Equal("Hel", chunks[0].Content);
        Assert.Equal("lo", chunks[1].Content);
        Assert.Equal("stop", chunks[1].FinishReason);
        Assert.Null(chunks[2].Content);
        Assert.Equal(4, chunks[2].Usage!.TotalTokens);
        Assert.Contains("\"stream\":true", handler.LastRequestBody);
        Assert.Contains("\"model\":\"openai/gpt-4o\"", handler.LastRequestBody);
    }

    [Fact]
    public async Task Client_Chat_CompleteStreamAsync_request_overload_validates_eagerly()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("data: [DONE]\n", Encoding.UTF8, MediaTypeHeaderValue.Parse("text/event-stream")),
        });
        using var client = new RodiumAiClient(new HttpClient(handler), Options());

        Assert.Throws<ArgumentException>(() => client.Chat.CompleteStreamAsync("  "));
        Assert.Throws<ArgumentOutOfRangeException>(() => client.Chat.CompleteStreamAsync(
            new ChatCompletionRequest("openai/gpt-4o", [ChatMessage.User("hi")], Temperature: 3)));
        Assert.Equal(0, handler.CallCount);

        await foreach (var _ in client.Chat.CompleteStreamAsync(
            new ChatCompletionRequest("anthropic/claude-3-5-sonnet", [ChatMessage.User("hi")], MaxTokens: 12))) { }

        Assert.Contains("\"model\":\"anthropic/claude-3-5-sonnet\"", handler.LastRequestBody);
        Assert.Contains("\"max_tokens\":12", handler.LastRequestBody);
        Assert.Contains("\"stream\":true", handler.LastRequestBody);
    }
}
