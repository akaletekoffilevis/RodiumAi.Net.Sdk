using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure;
using RodiumAi.Infrastructure.Dtos;
using Xunit;

namespace RodiumAi.Infrastructure.UnitTests;

public class RodiumAiSseStreamingTests
{
    private static RodiumAiOptions Options(int maxRetries = 0) =>
        new() { ApiKey = "rd_sk_test", BaseUrl = "https://api.rodiumai.io/v1", MaxRetries = maxRetries };

    private static ChatCompletionRequest Request() =>
        new("openai/gpt-4o", [ChatMessage.User("Hello")]);

    [Fact]
    public async Task SendStreamAsync_reads_data_lines_ignores_comments_and_stops_at_done()
    {
        var sse = string.Join("\n",
            "",
            "event: message",
            "data: {\"choices\":[{\"delta\":{\"content\":\"Hel\"}}]}",
            "",
            "data: {\"choices\":[{\"delta\":{\"content\":\"lo\"}}]}",
            "data: [DONE]",
            "data: {\"should\":\"not be read\"}",
            "");
        var handler = new StubHttpMessageHandler(_ => StubResponses.Sse(sse));
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());

        var payloads = new List<string>();
        await foreach (var payload in http.SendStreamAsync(HttpMethod.Post, "chat/completions", new { Stream = true }))
            payloads.Add(payload);

        Assert.Equal(2, payloads.Count);
        Assert.Contains("Hel", payloads[0]);
        Assert.Contains("lo", payloads[1]);
        Assert.Equal("text/event-stream", handler.LastRequest!.Headers.Accept!.ToString());
        Assert.Contains("\"stream\":true", handler.LastRequestBody);
        Assert.True(handler.LastRequest.Headers.Contains("X-Request-ID"));
        Assert.Equal("dotnet/0.4.0", handler.LastRequest.Headers.GetValues("X-RodiumAI-SDK").First());
    }

    [Fact]
    public async Task StreamAsync_yields_delta_finish_reason_and_final_usage_only_chunk()
    {
        var sse = string.Join("\n",
            "data: {\"id\":\"chatcmpl-1\",\"object\":\"chat.completion.chunk\",\"choices\":[{\"index\":0,\"delta\":{\"role\":\"assistant\",\"content\":\"Sun\"},\"finish_reason\":null}]}",
            "",
            "data: {\"id\":\"chatcmpl-1\",\"choices\":[{\"index\":0,\"delta\":{\"content\":\"rise\"},\"finish_reason\":\"stop\"}]}",
            "data: {\"id\":\"chatcmpl-1\",\"choices\":[],\"usage\":{\"prompt_tokens\":14,\"completion_tokens\":17,\"total_tokens\":31}}",
            "data: [DONE]",
            "");
        var http = new RodiumAiHttpClient(new HttpClient(new StubHttpMessageHandler(_ => StubResponses.Sse(sse))), Options());
        var client = new ChatCompletionClient(http);

        var chunks = new List<ChatCompletionChunk>();
        await foreach (var chunk in client.StreamAsync(Request()))
            chunks.Add(chunk);

        Assert.Equal(3, chunks.Count);
        Assert.Equal("chatcmpl-1", chunks[0].Id);
        Assert.Equal("openai/gpt-4o", chunks[0].Model);
        Assert.Equal("Sun", chunks[0].Content);
        Assert.Null(chunks[0].FinishReason);
        Assert.Equal("rise", chunks[1].Content);
        Assert.Equal("stop", chunks[1].FinishReason);
        Assert.Null(chunks[2].Content);
        var usage = Assert.IsType<ChatUsage>(chunks[2].Usage);
        Assert.Equal(31, usage.TotalTokens);
        Assert.Equal(14, usage.PromptTokens);
        Assert.Equal(17, usage.CompletionTokens);
    }

    [Fact]
    public async Task StreamAsync_throws_mapped_exception_on_inband_error()
    {
        var sse = string.Join("\n",
            "data: {\"choices\":[{\"index\":0,\"delta\":{\"content\":\"partial\"}}]}",
            "data: {\"error\":{\"message\":\"provider unavailable\",\"type\":\"server_error\",\"code\":\"provider_unavailable\"}}",
            "data: [DONE]",
            "");
        var http = new RodiumAiHttpClient(new HttpClient(new StubHttpMessageHandler(_ => StubResponses.Sse(sse))), Options());
        var client = new ChatCompletionClient(http);

        var ex = await Assert.ThrowsAsync<RodiumAiException>(async () =>
        {
            await foreach (var _ in client.StreamAsync(Request())) { }
        });
        Assert.Equal("provider_unavailable", ex.ErrorCode);
        Assert.Equal("provider unavailable", ex.Message);
        Assert.Null(ex.StatusCode);
    }

    [Fact]
    public async Task StreamAsync_throws_rate_limit_exception_on_inband_429_error()
    {
        var sse = "data: {\"error\":{\"message\":\"slow down\",\"type\":\"rate_limit_exceeded\",\"code\":\"rate_limit_exceeded\"}}\ndata: [DONE]\n";
        var http = new RodiumAiHttpClient(new HttpClient(new StubHttpMessageHandler(_ => StubResponses.Sse(sse))), Options());
        var client = new ChatCompletionClient(http);

        await Assert.ThrowsAsync<RodiumAiRateLimitException>(async () =>
        {
            await foreach (var _ in client.StreamAsync(Request())) { }
        });
    }

    [Fact]
    public async Task StreamAsync_throws_on_malformed_json_payload()
    {
        var sse = "data: {bad\ndata: [DONE]\n";
        var http = new RodiumAiHttpClient(new HttpClient(new StubHttpMessageHandler(_ => StubResponses.Sse(sse))), Options());
        var client = new ChatCompletionClient(http);

        var ex = await Assert.ThrowsAsync<RodiumAiException>(async () =>
        {
            await foreach (var _ in client.StreamAsync(Request())) { }
        });
        Assert.Equal("invalid_json", ex.ErrorCode);
    }

    [Fact]
    public async Task StreamAsync_propagates_caller_cancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var sse = "data: {\"choices\":[{\"delta\":{\"content\":\"Hi\"}}]}\ndata: [DONE]\n";
        var handler = new StubHttpMessageHandler(_ => StubResponses.Sse(sse));
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var client = new ChatCompletionClient(http);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            await foreach (var _ in client.StreamAsync(Request(), cts.Token)) { }
        });
    }

    [Fact]
    public async Task StreamAsync_uses_response_request_id_when_inband_error_omits_it()
    {
        var sse = "data: {\"error\":{\"message\":\"provider down\",\"code\":\"provider_unavailable\"}}\ndata: [DONE]\n";
        var response = StubResponses.Sse(sse, new() { ["X-Request-ID"] = "req-sse-1" });
        var http = new RodiumAiHttpClient(new HttpClient(new StubHttpMessageHandler(_ => response)), Options());
        var client = new ChatCompletionClient(http);

        var ex = await Assert.ThrowsAsync<RodiumAiException>(async () =>
        {
            await foreach (var _ in client.StreamAsync(Request())) { }
        });
        Assert.Equal("req-sse-1", ex.RequestId);
    }

    [Fact]
    public async Task SendStreamAsync_rejects_non_sse_content_type()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{\"error\":\"unexpected\"}", Encoding.UTF8,
                MediaTypeHeaderValue.Parse("application/json")),
        };
        response.Headers.TryAddWithoutValidation("X-Request-ID", "req-bad-type");
        var http = new RodiumAiHttpClient(new HttpClient(new StubHttpMessageHandler(_ => response)), Options());

        var ex = await Assert.ThrowsAsync<RodiumAiException>(async () =>
        {
            await foreach (var _ in http.SendStreamAsync(HttpMethod.Post, "chat/completions", new { Stream = true })) { }
        });
        Assert.Equal("invalid_content_type", ex.ErrorCode);
        Assert.Equal("req-bad-type", ex.RequestId);
    }

    [Fact]
    public async Task SendStreamAsync_wraps_midstream_io_error_as_network_exception()
    {
        var stream = new FailingStream(Encoding.UTF8.GetBytes("data: {\"choices\":[{\"delta\":{\"content\":\"A\"}}]}\n"));
        var content = new StreamContent(stream);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("text/event-stream");
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());

        var payloads = new List<string>();
        var ex = await Assert.ThrowsAsync<RodiumAiNetworkException>(async () =>
        {
            await foreach (var payload in http.SendStreamAsync(HttpMethod.Post, "chat/completions", new { Stream = true }))
                payloads.Add(payload);
        });
        Assert.Single(payloads);
        Assert.Equal("network_error", ex.ErrorCode);
    }

    [Fact]
    public async Task SendStreamAsync_disposes_response_on_early_break()
    {
        var stream = new TrackingStream(Encoding.UTF8.GetBytes("data: {\"choices\":[{\"delta\":{\"content\":\"A\"}}]}\ndata: [DONE]\n"));
        var content = new StreamContent(stream);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse("text/event-stream");
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());

        await foreach (var _ in http.SendStreamAsync(HttpMethod.Post, "chat/completions", new { Stream = true }))
            break;

        Assert.True(stream.Disposed);
    }

    private sealed class TrackingStream(byte[] bytes) : MemoryStream(bytes)
    {
        public bool Disposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }

    private sealed class FailingStream(byte[] bytes) : MemoryStream(bytes)
    {
        private bool _delivered;

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_delivered)
            {
                _delivered = true;
                return await base.ReadAsync(buffer, cancellationToken);
            }
            throw new IOException("connection dropped mid-stream");
        }

        public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            if (!_delivered)
            {
                _delivered = true;
                return await base.ReadAsync(buffer, offset, count, cancellationToken);
            }
            throw new IOException("connection dropped mid-stream");
        }
    }
}
