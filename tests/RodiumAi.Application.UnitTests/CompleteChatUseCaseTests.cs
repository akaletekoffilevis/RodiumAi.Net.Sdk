using RodiumAi.Application;
using RodiumAi.Domain;
using Xunit;

namespace RodiumAi.Application.UnitTests;

internal sealed class FakeChatClient : IChatCompletionClient
{
    public ChatCompletionRequest? LastRequest { get; private set; }
    public ChatCompletion Response { get; set; } = new ChatCompletion("id", "openai/gpt-4o", "ok");

    public Task<ChatCompletion> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default)
    {
        LastRequest = request;
        return Task.FromResult(Response);
    }
}

public class CompleteChatUseCaseTests
{
    private static RodiumAiOptions Options(string? key = "rd_sk_test") => new() { ApiKey = key };

    [Fact]
    public async Task CompleteAsync_rejects_empty_prompt()
    {
        var useCase = new CompleteChatUseCase(new FakeChatClient(), Options());
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(
            new ChatCompletionRequest(null, [ChatMessage.User("  ")])));
    }

    [Fact]
    public async Task CompleteAsync_rejects_temperature_out_of_range()
    {
        var useCase = new CompleteChatUseCase(new FakeChatClient(), Options());
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => useCase.ExecuteAsync(
            new ChatCompletionRequest(null, [ChatMessage.User("hi")], Temperature: 2.1)));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => useCase.ExecuteAsync(
            new ChatCompletionRequest(null, [ChatMessage.User("hi")], Temperature: -0.1)));
    }

    [Fact]
    public async Task CompleteAsync_rejects_non_positive_max_tokens_and_empty_messages()
    {
        var useCase = new CompleteChatUseCase(new FakeChatClient(), Options());
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => useCase.ExecuteAsync(
            new ChatCompletionRequest(null, [ChatMessage.User("hi")], MaxTokens: 0)));
        await Assert.ThrowsAsync<ArgumentException>(() => useCase.ExecuteAsync(
            new ChatCompletionRequest(null, [])));
    }

    [Fact]
    public async Task CompleteAsync_resolves_default_model_and_delegates()
    {
        var fake = new FakeChatClient();
        var useCase = new CompleteChatUseCase(fake, Options());
        await useCase.ExecuteAsync(new ChatCompletionRequest(null, [ChatMessage.User("hi")]));
        Assert.Equal("openai/gpt-4o", fake.LastRequest!.Model);
    }
}
