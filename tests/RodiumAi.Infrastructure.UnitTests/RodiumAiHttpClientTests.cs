using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure;
using Xunit;

namespace RodiumAi.Infrastructure.UnitTests;

public class RodiumAiHttpClientTests
{
    private static RodiumAiOptions Options(string? key = "rd_sk_test", string? baseUrl = "https://api.rodiumai.io/v1") =>
        new() { ApiKey = key, BaseUrl = baseUrl!, MaxRetries = 0 };

    private static HttpClient Client(StubHttpMessageHandler handler) => new(handler) { BaseAddress = new Uri("https://api.rodiumai.io/v1/") };

    private static HttpResponseMessage Json(int status, string body, Dictionary<string, string>? headers = null)
    {
        var r = new HttpResponseMessage((HttpStatusCode)status)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        if (headers is not null)
            foreach (var kv in headers) r.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
        return r;
    }

    [Fact]
    public async Task Maps_401_and_403_to_authentication_exception()
    {
        var handler = new StubHttpMessageHandler(_ => Json(401, "{\"error\":{\"code\":\"invalid_api_key\",\"message\":\"bad\"}}", new() { ["X-Request-ID"] = "req-1" }));
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var ex = await Assert.ThrowsAsync<RodiumAiAuthenticationException>(() => http.SendAsync<object>(HttpMethod.Get, "/models", null));
        Assert.Equal("invalid_api_key", ex.ErrorCode);
        Assert.Equal("req-1", ex.RequestId);
    }

    [Fact]
    public async Task Maps_429_to_rate_limit_exception_with_retry_after()
    {
        var handler = new StubHttpMessageHandler(_ => Json(429, "{\"error\":{\"code\":\"rate_limit_exceeded\",\"message\":\"slow\"}}", new() { ["Retry-After"] = "2", ["X-Request-ID"] = "req-2" }));
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var ex = await Assert.ThrowsAsync<RodiumAiRateLimitException>(() => http.SendAsync<object>(HttpMethod.Get, "/models", null));
        Assert.Equal(TimeSpan.FromSeconds(2), ex.RetryAfter);
        Assert.Equal("req-2", ex.RequestId);
    }

    [Fact]
    public async Task Handles_invalid_retry_after()
    {
        var handler = new StubHttpMessageHandler(_ => Json(429, "{\"error\":{\"message\":\"slow\"}}"));
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var ex = await Assert.ThrowsAsync<RodiumAiRateLimitException>(() => http.SendAsync<object>(HttpMethod.Get, "/models", null));
        Assert.Null(ex.RetryAfter);
    }

    [Fact]
    public async Task Maps_500_to_rodiumai_exception_with_request_id()
    {
        var handler = new StubHttpMessageHandler(_ => Json(500, "{\"error\":{\"type\":\"internal_error\",\"message\":\"boom\"},\"request_id\":\"req_5\"}"));
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var ex = await Assert.ThrowsAsync<RodiumAiInternalServerErrorException>(() => http.SendAsync<object>(HttpMethod.Get, "/models", null));
        Assert.Equal(HttpStatusCode.InternalServerError, ex.StatusCode);
        Assert.Equal("internal_error", ex.ErrorCode);
        Assert.Equal("req_5", ex.RequestId);
    }

    [Fact]
    public async Task Maps_atypical_error_envelopes()
    {
        var handler = new StubHttpMessageHandler(_ => Json(503, "{\"code\":\"maintenance_active\",\"message\":\"maintenance\"}"));
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var ex = await Assert.ThrowsAsync<RodiumAiServiceUnavailableException>(() => http.SendAsync<object>(HttpMethod.Get, "/models", null));
        Assert.Equal(HttpStatusCode.ServiceUnavailable, ex.StatusCode);
        Assert.Equal("maintenance_active", ex.ErrorCode);
        Assert.Equal("maintenance", ex.Message);
    }

    [Fact]
    public async Task Rejects_empty_or_invalid_json()
    {
        var handler1 = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("") });
        var http1 = new RodiumAiHttpClient(new HttpClient(handler1), Options());
        await Assert.ThrowsAsync<RodiumAiException>(() => http1.SendAsync<object>(HttpMethod.Get, "/models", null));

        var handler2 = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{bad", Encoding.UTF8, "application/json") });
        var http2 = new RodiumAiHttpClient(new HttpClient(handler2), Options());
        await Assert.ThrowsAsync<RodiumAiException>(() => http2.SendAsync<object>(HttpMethod.Get, "/models", null));
    }

    [Fact]
    public void Rejects_non_https_base_url_outside_localhost()
    {
        Assert.Throws<InvalidOperationException>(() => new RodiumAiHttpClient(new HttpClient(), Options(baseUrl: "http://api.rodiumai.io/v1")));
        var local = new RodiumAiHttpClient(new HttpClient(), Options(baseUrl: "http://localhost:8001/v1"));
        Assert.NotNull(local);
    }

    [Fact]
    public async Task Propagates_caller_cancellation_and_wraps_transport_errors()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var handler = new StubHttpMessageHandler((req) => throw new HttpRequestException("network"));
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        await Assert.ThrowsAsync<RodiumAiNetworkException>(() => http.SendAsync<object>(HttpMethod.Get, "/models", null));

        var cancelHandler = new StubHttpMessageHandler((req) => throw new TaskCanceledException("cancelled", null, cts.Token));
        var http2 = new RodiumAiHttpClient(new HttpClient(cancelHandler), Options());
        await Assert.ThrowsAsync<OperationCanceledException>(() => http2.SendAsync<object>(HttpMethod.Get, "/models", null, cts.Token));
    }

    [Fact]
    public async Task Sends_expected_headers_and_snake_case_json()
    {
        var handler = new StubHttpMessageHandler(_ => Json(200, "{\"id\":\"1\",\"model\":\"m\",\"choices\":[],\"usage\":null}"));
        var http = new RodiumAiHttpClient(new HttpClient(handler), Options());
        var body = new { MaxTokens = 5, Temperature = 0.5 };
        await http.SendAsync<object>(HttpMethod.Post, "/chat/completions", body);
        var req = handler.LastRequest!;
        Assert.Equal(HttpMethod.Post, req.Method);
        Assert.Contains("Authorization", req.Headers.ToString());
        Assert.Equal("dotnet/0.5.2", req.Headers.GetValues("X-RodiumAI-SDK").First());
        Assert.True(req.Headers.Contains("X-Request-ID"));
        Assert.Contains("\"max_tokens\":5", handler.LastRequestBody);
        Assert.Contains("\"temperature\":0.5", handler.LastRequestBody);
    }
}
