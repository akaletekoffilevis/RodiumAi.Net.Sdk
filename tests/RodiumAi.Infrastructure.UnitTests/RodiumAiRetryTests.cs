using System.Net;
using System.Net.Http;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure;
using RodiumAi.Infrastructure.Dtos;
using Xunit;

namespace RodiumAi.Infrastructure.UnitTests;

public class RodiumAiRetryTests
{
    private static RodiumAiOptions Options(int maxRetries = 2) =>
        new() { ApiKey = "rd_sk_test", BaseUrl = "https://api.rodiumai.io/v1", MaxRetries = maxRetries };

    private static RodiumAiHttpClient Client(HttpMessageHandler handler, RodiumAiOptions options)
    {
        var http = new RodiumAiHttpClient(new HttpClient(handler), options);
        http.RetryDelayProvider = (_, _) => TimeSpan.Zero;
        return http;
    }

    [Fact]
    public async Task Retries_429_and_honours_retry_after_before_succeeding()
    {
        var handler = new StubHttpMessageHandler([
            StubResponses.Json(429, "{\"error\":{\"code\":\"rate_limit_exceeded\",\"message\":\"slow\"}}", new() { ["Retry-After"] = "2" }),
            StubResponses.Json(200, "{\"id\":\"c1\",\"model\":\"openai/gpt-4o\",\"choices\":[{\"index\":0,\"message\":{\"role\":\"assistant\",\"content\":\"ok\"},\"finish_reason\":\"stop\"}]}"),
        ]);
        RodiumAiException? observed = null;
        var http = Client(handler, Options());
        http.RetryDelayProvider = (_, ex) =>
        {
            observed = ex;
            return TimeSpan.Zero;
        };

        var response = await http.SendAsync<ChatCompletionResponseDto>(HttpMethod.Post, "chat/completions", new { Model = "openai/gpt-4o" });

        Assert.Equal(2, handler.CallCount);
        Assert.Equal("ok", response.Choices![0].Message!.Content);
        var rateLimit = Assert.IsType<RodiumAiRateLimitException>(observed);
        Assert.Equal(TimeSpan.FromSeconds(2), rateLimit.RetryAfter);
    }

    [Fact]
    public async Task Retries_transient_5xx_until_success()
    {
        var handler = new StubHttpMessageHandler([
            StubResponses.Json(500, "{\"error\":{\"type\":\"internal_error\",\"message\":\"boom\"}}"),
            StubResponses.Json(502, "{\"error\":{\"type\":\"server_error\",\"code\":\"provider_unavailable\",\"message\":\"down\"}}"),
            StubResponses.Json(200, "{\"data\":[]}"),
        ]);
        var http = Client(handler, Options(maxRetries: 2));

        await http.SendAsync<ModelListResponseDto>(HttpMethod.Get, "models", null);

        Assert.Equal(3, handler.CallCount);
    }

    [Fact]
    public async Task Throws_last_typed_exception_when_retries_are_exhausted()
    {
        var handler = new StubHttpMessageHandler([
            StubResponses.Json(503, "{\"code\":\"maintenance_active\",\"message\":\"m1\"}"),
            StubResponses.Json(503, "{\"code\":\"maintenance_active\",\"message\":\"m2\"}"),
            StubResponses.Json(500, "{\"error\":{\"type\":\"internal_error\",\"message\":\"m3\"},\"request_id\":\"req-final\"}"),
        ]);
        var http = Client(handler, Options(maxRetries: 2));

        var ex = await Assert.ThrowsAsync<RodiumAiInternalServerErrorException>(() =>
            http.SendAsync<object>(HttpMethod.Get, "models", null));

        Assert.Equal(3, handler.CallCount);
        Assert.Equal(HttpStatusCode.InternalServerError, ex.StatusCode);
        Assert.Equal("m3", ex.Message);
        Assert.Equal("req-final", ex.RequestId);
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(402)]
    [InlineData(403)]
    [InlineData(404)]
    public async Task Does_not_retry_non_retryable_client_errors(int status)
    {
        var handler = new StubHttpMessageHandler([
            StubResponses.Json(status, "{\"error\":{\"message\":\"nope\"}}"),
            StubResponses.Json(200, "{}"),
        ]);
        var http = Client(handler, Options(maxRetries: 2));

        var ex = await Assert.ThrowsAnyAsync<RodiumAiException>(() =>
            http.SendAsync<object>(HttpMethod.Get, "models", null));

        Assert.Equal(1, handler.CallCount);
        Assert.Equal((HttpStatusCode)status, ex.StatusCode);
    }

    [Fact]
    public async Task Does_not_retry_caller_cancellation()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var handler = new StubHttpMessageHandler(_ => throw new TaskCanceledException("cancelled", null, cts.Token));
        var http = Client(handler, Options(maxRetries: 2));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            http.SendAsync<object>(HttpMethod.Get, "models", null, cts.Token));

        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task Retries_streaming_request_when_http_error_precedes_the_stream()
    {
        var handler = new StubHttpMessageHandler([
            StubResponses.Json(503, "{\"code\":\"maintenance_active\",\"message\":\"maintenance\"}"),
            StubResponses.Sse("data: {\"choices\":[{\"delta\":{\"content\":\"Hi\"}}]}\ndata: [DONE]\n"),
        ]);
        var http = Client(handler, Options(maxRetries: 1));

        var payloads = new List<string>();
        await foreach (var payload in http.SendStreamAsync(HttpMethod.Post, "chat/completions", new { Stream = true }))
            payloads.Add(payload);

        Assert.Equal(2, handler.CallCount);
        Assert.Single(payloads);
        Assert.Contains("Hi", payloads[0]);
    }

    [Fact]
    public async Task Keeps_same_request_id_across_retries()
    {
        var ids = new List<string?>();
        var responses = new Queue<HttpResponseMessage>([
            StubResponses.Json(429, "{\"error\":{\"message\":\"slow\"}}", new() { ["Retry-After"] = "1" }),
            StubResponses.Json(200, "{}"),
        ]);
        var handler = new StubHttpMessageHandler(req =>
        {
            ids.Add(req.Headers.GetValues("X-Request-ID").FirstOrDefault());
            return responses.Dequeue();
        });
        var http = Client(handler, Options(maxRetries: 1));

        await http.SendAsync<object>(HttpMethod.Get, "models", null);

        Assert.Equal(2, ids.Count);
        Assert.Equal(ids[0], ids[1]);
        Assert.False(string.IsNullOrWhiteSpace(ids[0]));
    }

    [Fact]
    public async Task Does_not_overflow_on_malformed_retry_after()
    {
        var handler = new StubHttpMessageHandler([
            StubResponses.Json(429, "{\"error\":{\"message\":\"slow\"}}", new() { ["Retry-After"] = "1e300" }),
            StubResponses.Json(429, "{\"error\":{\"message\":\"slow\"}}", new() { ["Retry-After"] = "Infinity" }),
            StubResponses.Json(200, "{}"),
        ]);
        var http = Client(handler, Options(maxRetries: 2));

        await http.SendAsync<object>(HttpMethod.Get, "models", null);

        Assert.Equal(3, handler.CallCount);
    }

    [Fact]
    public void ComputeRetryDelay_honours_retry_after_and_exponential_backoff_with_cap()
    {
        var http = new RodiumAiHttpClient(new HttpClient(), Options());
        var rateLimited = new RodiumAiRateLimitException("slow", TimeSpan.FromSeconds(2));
        var longRateLimit = new RodiumAiRateLimitException("slow", TimeSpan.FromSeconds(120));
        var serverError = new RodiumAiException(HttpStatusCode.BadGateway, "down");

        var fromHeader = http.ComputeRetryDelay(0, rateLimited);
        Assert.InRange(fromHeader, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2.25));

        var cappedHeader = http.ComputeRetryDelay(0, longRateLimit);
        Assert.InRange(cappedHeader, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60.25));

        var firstBackoff = http.ComputeRetryDelay(0, serverError);
        Assert.InRange(firstBackoff, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1.25));

        var secondBackoff = http.ComputeRetryDelay(1, serverError);
        Assert.InRange(secondBackoff, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(2.25));

        var cappedBackoff = http.ComputeRetryDelay(20, serverError);
        Assert.InRange(cappedBackoff, TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(60.25));
    }
}
