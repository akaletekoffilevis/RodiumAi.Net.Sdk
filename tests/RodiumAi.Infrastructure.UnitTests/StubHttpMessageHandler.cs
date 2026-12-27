using System.Net;
using System.Net.Http.Headers;
using System.Text;

namespace RodiumAi.Infrastructure.UnitTests;

internal sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Func<HttpRequestMessage, HttpResponseMessage> _responder;
    public HttpRequestMessage? LastRequest { get; private set; }
    public string? LastRequestBody { get; private set; }
    public int CallCount { get; private set; }

    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
    {
        _responder = responder;
    }

    public StubHttpMessageHandler(HttpResponseMessage response)
        : this(_ => response)
    {
    }

    public StubHttpMessageHandler(IEnumerable<HttpResponseMessage> responses)
    {
        var queue = new Queue<HttpResponseMessage>(responses);
        _responder = _ => queue.Count > 0
            ? queue.Dequeue()
            : throw new InvalidOperationException("No more stubbed responses.");
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        CallCount++;
        LastRequest = request;
        if (request.Content is not null)
            LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken);
        return _responder(request);
    }
}

internal static class StubResponses
{
    public static HttpResponseMessage Json(int status, string body, Dictionary<string, string>? headers = null)
    {
        var r = new HttpResponseMessage((HttpStatusCode)status)
        {
            Content = new StringContent(body, Encoding.UTF8, MediaTypeHeaderValue.Parse("application/json")),
        };
        if (headers is not null)
            foreach (var kv in headers) r.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
        return r;
    }

    public static HttpResponseMessage Sse(string body, Dictionary<string, string>? headers = null)
    {
        var r = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, MediaTypeHeaderValue.Parse("text/event-stream")),
        };
        if (headers is not null)
            foreach (var kv in headers) r.Headers.TryAddWithoutValidation(kv.Key, kv.Value);
        return r;
    }
}
