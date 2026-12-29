using System.Net;
using System.Net.Http;

namespace RodiumAi.Sdk.Testing;

/// <summary>Factory for a RodiumAiClient backed by a stub handler for tests.</summary>
public static class FakeRodiumAiClient
{
    public static RodiumAiClient Create(StubHttpMessageHandler handler, string apiKey = "rd_sk_test")
    {
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://api.rodiumai.io/v1/") };
        return new RodiumAiClient(http, new RodiumAi.Application.RodiumAiOptions { ApiKey = apiKey });
    }

    public static RodiumAiClient Create(Func<HttpRequestMessage, HttpResponseMessage> factory, string apiKey = "rd_sk_test")
    {
        return Create(new StubHttpMessageHandler(factory), apiKey);
    }
}