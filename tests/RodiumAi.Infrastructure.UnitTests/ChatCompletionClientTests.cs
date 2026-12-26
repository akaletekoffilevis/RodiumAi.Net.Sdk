using System.Net;
using System.Net.Http;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure;
using Xunit;

namespace RodiumAi.Infrastructure.UnitTests;

public class ChatCompletionClientTests
{
    private static RodiumAiOptions Options() => new() { ApiKey = "rd_sk_test", BaseUrl = "https://api.rodiumai.io/v1" };

    [Fact]
    public async Task CompleteAsync_returns_first_choice_content()
    {
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"id\":\"chatcmpl-1\",\"model\":\"openai/gpt-4o\",\"choices\":[{\"index\":0,\"message\":{\"role\":\"assistant\",\"content\":\"RODI...\"},\"finish_reason\":\"stop\"}],\"usage\":{\"prompt_tokens\":28,\"completion_tokens\":112,\"total_tokens\":140}}", System.Text.Encoding.UTF8, "application/json"),
        });
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var client = new ChatCompletionClient(http);
        var result = await client.CompleteAsync(new ChatCompletionRequest(null, [ChatMessage.User("hi")]));
        Assert.Equal("chatcmpl-1", result.Id);
        Assert.Equal("openai/gpt-4o", result.Model);
        Assert.Equal("RODI...", result.Content);
        Assert.Equal(28, result.Usage!.PromptTokens);
        Assert.Equal(112, result.Usage.CompletionTokens);
        Assert.Equal(140, result.Usage.TotalTokens);
        Assert.Equal("stop", result.FinishReason);
    }

    [Fact]
    public async Task Handles_optional_response_fields()
    {
        var handler1 = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"id\":\"1\",\"choices\":[{\"index\":0,\"message\":{\"role\":\"assistant\",\"content\":\"ok\"},\"finish_reason\":null}],\"usage\":null}", System.Text.Encoding.UTF8, "application/json"),
        });
        var http1 = new RodiumAiHttpClient(new HttpClient(handler1), Options());
        var client1 = new ChatCompletionClient(http1);
        var r1 = await client1.CompleteAsync(new ChatCompletionRequest("openai/gpt-4o", [ChatMessage.User("hi")]));
        Assert.Equal("openai/gpt-4o", r1.Model);
        Assert.Null(r1.Usage);

        var handler2 = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"id\":\"2\",\"model\":\"m\",\"choices\":[]}", System.Text.Encoding.UTF8, "application/json"),
        });
        var http2 = new RodiumAiHttpClient(new HttpClient(handler2), Options());
        var client2 = new ChatCompletionClient(http2);
        await Assert.ThrowsAsync<RodiumAiException>(() => client2.CompleteAsync(new ChatCompletionRequest(null, [ChatMessage.User("hi")])));
    }
}
