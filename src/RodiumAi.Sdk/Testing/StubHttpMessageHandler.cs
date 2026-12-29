using System.Net;
using System.Net.Http;

namespace RodiumAi.Sdk.Testing;

/// <summary>HTTP handler that returns pre-configured responses for tests.</summary>
public sealed class StubHttpMessageHandler : HttpMessageHandler
{
    private readonly Queue<HttpResponseMessage> _responses = new();
    private readonly Func<HttpRequestMessage, HttpResponseMessage>? _factory;

    public StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> factory)
    {
        _factory = factory;
    }

    public StubHttpMessageHandler(IEnumerable<HttpResponseMessage> responses)
    {
        foreach (var r in responses) _responses.Enqueue(r);
    }

    public int CallCount { get; private set; }
    public HttpRequestMessage? LastRequest { get; private set; }
    public string? LastRequestBody { get; private set; }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        CallCount++;
        LastRequest = request;
        if (request.Content is not null)
            LastRequestBody = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (_factory is not null)
            return _factory(request);

        if (_responses.Count == 0)
            throw new InvalidOperationException("No more stubbed responses.");
        return _responses.Dequeue();
    }
}