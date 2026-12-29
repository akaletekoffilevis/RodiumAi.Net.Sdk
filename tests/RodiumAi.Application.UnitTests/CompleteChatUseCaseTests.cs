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

internal sealed class FakeStreamingChatClient : IChatStreamingClient
{
    public ChatCompletionRequest? LastRequest { get; private set; }
    public IReadOnlyList<ChatCompletionChunk> StreamResponse { get; set; } =
        [new ChatCompletionChunk("id", "openai/gpt-4o", "ok")];

    public IAsyncEnumerable<ChatCompletionChunk> StreamAsync(
        ChatCompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        LastRequest = request;
        return StreamCore(StreamResponse, cancellationToken);
    }

    private static async IAsyncEnumerable<ChatCompletionChunk> StreamCore(
        IReadOnlyList<ChatCompletionChunk> chunks,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
    {
        foreach (var chunk in chunks)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return chunk;
        }
        await Task.CompletedTask;
    }
}

public class CompleteChatUseCaseTests
{
    private static RodiumAiOptions Options(string? key = "rd_sk_test") => new() { ApiKey = key, DefaultModel = "openai/gpt-4o" };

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

    [Fact]
    public void CompleteChatUseCase_0_1_0_constructor_remains_compatible()
    {
        var useCase = new CompleteChatUseCase(new FakeChatClient(), Options());
        Assert.Throws<InvalidOperationException>(() => useCase.StreamAsync(
            new ChatCompletionRequest(null, [ChatMessage.User("hi")])));
    }

    [Fact]
    public void StreamAsync_validates_before_enumeration_and_resolves_default_model()
    {
        var fake = new FakeStreamingChatClient();
        var useCase = new CompleteChatUseCase(new FakeChatClient(), Options(), fake);

        Assert.Throws<ArgumentException>(() => useCase.StreamAsync(new ChatCompletionRequest(null, [])));
        Assert.Throws<ArgumentException>(() => useCase.StreamAsync(new ChatCompletionRequest(null, [ChatMessage.User("  ")])));
        Assert.Throws<ArgumentOutOfRangeException>(() => useCase.StreamAsync(
            new ChatCompletionRequest(null, [ChatMessage.User("hi")], Temperature: 2.1)));
        Assert.Throws<ArgumentOutOfRangeException>(() => useCase.StreamAsync(
            new ChatCompletionRequest(null, [ChatMessage.User("hi")], MaxTokens: 0)));

        var stream = useCase.StreamAsync(new ChatCompletionRequest(null, [ChatMessage.User("hi")]));
        Assert.Equal("openai/gpt-4o", fake.LastRequest!.Model);
        Assert.NotNull(stream);
    }

    [Fact]
    public async Task StreamAsync_yields_port_chunks_in_order()
    {
        var fake = new FakeStreamingChatClient
        {
            StreamResponse =
            [
                new ChatCompletionChunk("c1", "openai/gpt-4o", "Hel"),
                new ChatCompletionChunk("c1", "openai/gpt-4o", "lo", Usage: new ChatUsage(1, 2, 3)),
            ],
        };
        var useCase = new CompleteChatUseCase(new FakeChatClient(), Options(), fake);
        var chunks = new List<ChatCompletionChunk>();
        await foreach (var chunk in useCase.StreamAsync(new ChatCompletionRequest(null, [ChatMessage.User("hi")])))
            chunks.Add(chunk);

        Assert.Equal(2, chunks.Count);
        Assert.Equal("Hel", chunks[0].Content);
        Assert.Equal(3, chunks[1].Usage!.TotalTokens);
    }
}
