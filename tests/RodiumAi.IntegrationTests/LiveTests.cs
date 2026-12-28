using RodiumAi.Application;
using RodiumAi.Sdk;
using RodiumAi.Domain;

namespace RodiumAi.IntegrationTests;

public class LiveTests
{
    private static string? Key => Environment.GetEnvironmentVariable("RODIUMAI_API_KEY");

    [Fact]
    public async Task Chat_CompleteAsync_returns_content()
    {
        if (string.IsNullOrWhiteSpace(Key)) return;
        using var client = new RodiumAiClient(o => o.ApiKey = Key);
        var r = await client.Chat.CompleteAsync("Say hello in one word.");
        Assert.False(string.IsNullOrWhiteSpace(r.Content));
    }

    [Fact]
    public async Task Chat_CompleteStreamAsync_yields_tokens()
    {
        if (string.IsNullOrWhiteSpace(Key)) return;
        using var client = new RodiumAiClient(o => o.ApiKey = Key);
        var text = "";
        await foreach (var c in client.Chat.CompleteStreamAsync("Count from 1 to 3."))
        {
            if (c.Content is not null) text += c.Content;
        }
        Assert.False(string.IsNullOrWhiteSpace(text));
    }

    [Fact]
    public async Task Models_ListAsync_returns_models()
    {
        if (string.IsNullOrWhiteSpace(Key)) return;
        using var client = new RodiumAiClient(o => o.ApiKey = Key);
        var models = await client.Models.ListAsync();
        Assert.NotEmpty(models);
    }

    [Fact]
    public async Task Wallet_GetAsync_returns_balance()
    {
        if (string.IsNullOrWhiteSpace(Key)) return;
        using var client = new RodiumAiClient(o => o.ApiKey = Key);
        var w = await client.Wallet.GetAsync();
        Assert.True(w.BalanceRodi >= 0);
    }

    [Fact]
    public async Task Chat_invalid_model_throws_ModelNotFound()
    {
        if (string.IsNullOrWhiteSpace(Key)) return;
        using var client = new RodiumAiClient(o => o.ApiKey = Key);
        await Assert.ThrowsAsync<RodiumAi.Domain.RodiumAiModelNotFoundException>(() =>
            client.Chat.CompleteAsync(new ChatCompletionRequest("nope/does-not-exist", new[] { ChatMessage.User("hi") })));
    }
}