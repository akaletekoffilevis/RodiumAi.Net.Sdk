# RodiumAi.Sdk

**Unofficial .NET SDK for the RodiumAI API** — unified access to several AI models (GPT, Claude, Gemini, DeepSeek…) with billing in RODI credits and Mobile Money top-ups.

> OpenAI-compatible REST API: same endpoints and payloads as documented at [rodiumai.io/docs](https://www.rodiumai.io/docs).

## Links

| Resource | URL |
|---|---|
| **NuGet** | [nuget.org/packages/RodiumAi.Sdk](https://www.nuget.org/packages/RodiumAi.Sdk) |
| **Source code** | [github.com/akaletekoffilevis/RodiumAi.Net.Sdk](https://github.com/akaletekoffilevis/RodiumAi.Net.Sdk) |
| **API documentation** | [rodiumai.io/docs](https://www.rodiumai.io/docs) |
| **Dashboard and API keys** | [rodiumai.io/dashboard](https://www.rodiumai.io/dashboard) |

## Table of contents

- [Prerequisites](#prerequisites)
- [Installation](#installation)
- [Configuration](#configuration)
- [Quick start](#quick-start)
- [Dependency injection](#dependency-injection)
- [Chat completions](#chat-completions)
- [Streaming](#streaming)
- [Retries and backoff](#retries-and-backoff)
- [Model catalogue](#model-catalogue)
- [Error handling](#error-handling)
- [SDK reference](#sdk-reference)
- [Migration from OpenAI](#migration-from-openai)
- [Local development](#local-development)
- [Tests](#tests)
- [Architecture](#architecture)
- [Roadmap](#roadmap)
- [Contributing](#contributing)
- [License](#license)

## Prerequisites

- .NET SDK **10.x** (pinned by `global.json`).
- RodiumAI account + API key (`rd_sk_…`): [dashboard](https://www.rodiumai.io/dashboard).

## Installation

```bash
dotnet add package RodiumAi.Sdk
```

## Configuration

Environment variables (recommended):

```bash
export RODIUMAI_API_KEY=rd_sk_your_key
export RODIUMAI_BASE_URL=https://api.rodiumai.io/v1   # optional
export RODIUMAI_DEFAULT_MODEL=openai/gpt-4o            # optional
```

Constructor options:

```csharp
using RodiumAi.Sdk;

using var client = new RodiumAiClient(o =>
{
    o.ApiKey = "rd_sk_...";                 // or RODIUMAI_API_KEY
    o.BaseUrl = "https://api.rodiumai.io/v1";
    o.DefaultModel = "openai/gpt-4o";
    o.Timeout = TimeSpan.FromSeconds(60);
    o.StreamTimeout = TimeSpan.FromMinutes(10);
    o.MaxRetries = 2;
    o.RetryBaseDelay = TimeSpan.FromSeconds(1);
    o.RetryMaxDelay = TimeSpan.FromSeconds(60);
});
```

| Option | Environment variable | Default | Description |
|---|---|---|---|
| `ApiKey` | `RODIUMAI_API_KEY` | — | Secret key from the dashboard (required) |
| `BaseUrl` | `RODIUMAI_BASE_URL` | `https://api.rodiumai.io/v1` | Gateway base URL |
| `DefaultModel` | `RODIUMAI_DEFAULT_MODEL` | `openai/gpt-4o` | Model used by default |
| `Timeout` | — | 60 s | HTTP request timeout (JSON calls) |
| `StreamTimeout` | — | 10 min | SSE streaming timeout |
| `LogLevel` | — | — | Optional log level |
| `HttpMessageHandler` | — | — | Optional custom HTTP handler (tests, proxies) |
| `MaxRetries` | — | 2 | Retries after a `429` or `5xx` response |
| `RetryBaseDelay` | — | 1 s | Base delay for exponential backoff |
| `RetryMaxDelay` | — | 60 s | Cap for backoff and `Retry-After` |

Never commit API keys or `.env` files. For local development, store the key with `dotnet user-secrets set RODIUMAI_API_KEY rd_sk_...`; in production, inject it through your host's secret store or environment variables.

## Quick start

```csharp
using RodiumAi.Sdk;

using var client = new RodiumAiClient(o => o.ApiKey = "rd_sk_...");

var response = await client.Chat.CompleteAsync("Explain RODI credits in one sentence.");
Console.WriteLine(response.Content);
```

`RodiumAiClient` is `IDisposable`: in a short-lived console app use `using var`; in an ASP.NET Core app register it with dependency injection instead (below). You can also pass your own `HttpClient`:

```csharp
using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
using var client = new RodiumAiClient(http, new RodiumAiOptions { ApiKey = "rd_sk_..." });
```

## Dependency injection

`AddRodiumAi` registers `RodiumAiOptions`, the HTTP transport (`IHttpClientFactory`), the use cases, and a singleton `RodiumAiClient`:

```csharp
// Program.cs
using RodiumAi.Sdk;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRodiumAi(o =>
{
    o.ApiKey = builder.Configuration["RODIUMAI_API_KEY"]; // or leave unset to read the env var
    o.DefaultModel = "openai/gpt-4o";
    o.MaxRetries = 2;
});

var app = builder.Build();

app.MapPost("/ask", async (string prompt, RodiumAiClient client, CancellationToken ct) =>
{
    var result = await client.Chat.CompleteAsync(prompt, cancellationToken: ct);
    return Results.Ok(new { result.Content, result.Usage });
});

app.MapPost("/ask/stream", async (string prompt, RodiumAiClient client, HttpResponse response, CancellationToken ct) =>
{
    response.ContentType = "text/plain; charset=utf-8";
    await foreach (var chunk in client.Chat.CompleteStreamAsync(prompt, cancellationToken: ct))
    {
        if (chunk.Content is { } text)
            await response.WriteAsync(text, ct);
    }
});

app.Run();
```

To customise the underlying `HttpClient` (proxy, extra headers, logging handlers), configure the typed client named `"RodiumAiHttpClient"` after `AddRodiumAi`:

```csharp
builder.Services.AddHttpClient("RodiumAiHttpClient")
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler { /* ... */ });
```

## Chat completions

`POST /v1/chat/completions` — OpenAI-compatible chat.

### Parameters

| Parameter | Required | Type | Default | Description |
|---|---|---|---|---|
| `Model` | no | string | `openai/gpt-4o` | Catalogue id or smart alias |
| `Messages` | yes | `IReadOnlyList<ChatMessage>` | — | `{role, content}` messages |
| `Temperature` | no | double? | — | 0 to 2 |
| `MaxTokens` | no | int? | model max | Maximum tokens to generate |
| `TopP` | no | double? | — | Nucleus sampling, 0 to 1 |
| `Stop` | no | string / string[] | — | Stop sequences |
| `Tools` | no | `IReadOnlyList<ChatTool>` | — | Function tools |
| `ToolChoice` | no | string / `ChatToolChoice` | — | `auto` / `none` / `required` / function |
| `ResponseFormat` | no | string / `ChatResponseFormat` | — | `json_object` / `json_schema` |
| `N` | no | int? | 1 | Number of choices |
| `Seed` | no | int? | — | Deterministic seed |
| `SessionId` | no | string? | — | Conversation id for custom models |

### Basic usage

```csharp
var r = await client.Chat.CompleteAsync("What is RodiumAI?");

var r2 = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o",
    [ChatMessage.User("Explain Laravel Service Providers.")],
    Temperature: 0.5,
    MaxTokens: 500));
```

### Multi-turn conversation

```csharp
var messages = new List<ChatMessage>
{
    ChatMessage.User("My name is Amina."),
    ChatMessage.Assistant("Nice to meet you, Amina!"),
    ChatMessage.User("What is my name?"),
};
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(null, messages));
```

### Smart routing

```csharp
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "rodiumai/smart", [ChatMessage.User("Summarize RODI credits.")]));
```

### Vision (multimodal)

```csharp
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o",
    [ChatMessage.User(
        [new ChatTextPart("What is in this image?"),
         ChatMessage.UserImage("https://example.com/photo.jpg", detail: "high")])]));
```

### Tool calling

```csharp
var tools = new[] { new ChatTool("get_weather", "Get weather for a city",
    JsonDocument.Parse("{\"type\":\"object\",\"properties\":{\"city\":{\"type\":\"string\"}}}").RootElement) };

var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o", [ChatMessage.User("Weather in Cotonou?")],
    Tools: tools, ToolChoice: "auto"));
```

### Structured JSON output

```csharp
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o", [ChatMessage.User("Return {name, age} as JSON.")],
    ResponseFormat: "json_object"));
```

### Three call styles

```csharp
// Flat
var a = await client.CompleteAsync("Hello", model: "openai/gpt-4o");

// Fluent (immutable builder)
var b = await client.WithModel("openai/gpt-4o")
                    .WithTemperature(0.2)
                    .WithMaxTokens(256)
                    .CompleteAsync("Hello");

// OpenAI-style nested
var c = await client.Chat.Completions.CreateAsync(
    new ChatCompletionRequest("openai/gpt-4o", [ChatMessage.User("Hello")]));
```

### Enriched response (0.3.0)

```csharp
var r = await client.Chat.CompleteAsync("Hello");
Console.WriteLine(r.CostRodi);   // null today (gateway does not return RODI amount)
Console.WriteLine(r.Routing);    // non-null only for smart aliases
Console.WriteLine(r.Raw);        // full JSON envelope as JsonElement?
```

## Streaming

`POST /v1/chat/completions` with `"stream": true` returns SSE events. `CompleteStreamAsync` exposes them as an `IAsyncEnumerable<ChatCompletionChunk>` and stops at `data: [DONE]`.

```csharp
using RodiumAi.Domain;

await foreach (var chunk in client.Chat.CompleteStreamAsync("Write a haiku about Africa."))
{
    if (chunk.Content is { } text)
        Console.Write(text);
    if (chunk.Usage is { } usage)
        Console.WriteLine($"\nTokens: {usage.TotalTokens}");
}
```

The full request overload is also available:

```csharp
await foreach (var chunk in client.Chat.CompleteStreamAsync(new ChatCompletionRequest(
    "openai/gpt-4o", [ChatMessage.User("Summarize RODI credits.")], MaxTokens: 200)))
{
    Console.Write(chunk.Content);
}
```

- `ChatCompletionChunk` carries `Id`, `Model`, `Content` (the delta text), `FinishReason` and `Usage`.
- The last chunk before `[DONE]` carries token counts in `Usage` with `Content == null` and an empty `choices` array on the wire.
- Errors that occur after the stream has started arrive in-band as an `error` event and throw `RodiumAiException` (`StatusCode == null`) or `RodiumAiRateLimitException` (`StatusCode == 429`, `RetryAfter == null`) for `rate_limit_exceeded`. They are not retried because generation has already started.
- Dispose the enumeration early (or cancel its `CancellationToken`) to stop generation; you are billed for delivered output.
- Some reasoning models stay silent before the first token. Set `o.Timeout = TimeSpan.FromMinutes(5)` (or higher) when streaming long generations.

### Collect the full text

```csharp
var text = new StringBuilder();
ChatUsage? usage = null;

await foreach (var chunk in client.Chat.CompleteStreamAsync("Summarize RODI credits."))
{
    if (chunk.Content is { } delta) text.Append(delta);
    if (chunk.Usage is not null) usage = chunk.Usage;
}

Console.WriteLine($"{text}\nTotal tokens: {usage?.TotalTokens}");
```

### Stop early or cancel

```csharp
using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
var written = 0;

await foreach (var chunk in client.Chat.CompleteStreamAsync("Write a long story.", cancellationToken: cts.Token))
{
    if (chunk.Content is not { } delta) continue;
    Console.Write(delta);
    written += delta.Length;
    if (written > 500) break; // disposes the HTTP response and stops generation
}
```

## Retries and backoff

`RodiumAiHttpClient` retries transient failures automatically before the response body or stream is consumed:

- **Retryable:** `429` (wait for `Retry-After`, capped by `RetryMaxDelay`, plus jitter) and `5xx` (exponential backoff with jitter, capped by `RetryMaxDelay`).
- **Not retryable:** all other `4xx` (bad request, auth, balance, quota), network errors, timeouts and caller cancellation. In-band stream errors are not retried either.
- `MaxRetries` defaults to `2` (three attempts total); set it to `0` to disable retries. The same `X-Request-ID` is kept across attempts.
- Retries apply to both `GET` and `POST` requests. For `POST`, a response may be delivered more than once if a transient failure happens after the gateway processed it; use a unique request id in your own logs for correlation.

```csharp
using var client = new RodiumAiClient(o =>
{
    o.ApiKey = "rd_sk_...";
    o.MaxRetries = 3;
    o.RetryBaseDelay = TimeSpan.FromMilliseconds(500);
    o.RetryMaxDelay = TimeSpan.FromSeconds(30);
});
```

## Model catalogue

```csharp
var models = await client.Models.ListAsync();
foreach (var m in models)
    Console.WriteLine($"{m.Id} ({m.Provider})");
```

Each `ModelInfo` exposes `Id`, `Provider`, `DisplayName`, plus (0.3.0) `Object`, `Created`, `OwnedBy`, `ProviderSlug`, `Description`, `SortOrder`, `Pricing` (`ModelPricing`), `Capabilities` (`ModelCapabilities`), `Tier` (`ModelTier`), `Status`, `UnavailableMessage`, `RateLimits` (`ModelRateLimits`), `Kind`, `Profile`.

```csharp
var model = await client.Models.GetAsync("openai/gpt-4o");
Console.WriteLine(model.Capabilities?.SupportsVision);

var coding = await client.Models.ListCodingAsync();
var wallet = await client.Wallet.GetAsync();
Console.WriteLine(wallet.BalanceRodi);

var pricing = await client.Pricing.GetAsync("openai/gpt-4o");
```

## Generative resources (0.4.0)

```csharp
// Embeddings
var emb = await client.Embeddings.CreateAsync("openai/text-embedding-3-small", new[] { "hello" });
Console.WriteLine(emb.Embeddings[0].Values.Count);

// Images
var img = await client.Images.GenerateAsync("openai/gpt-image-1", "A sunset over Cotonou", n: 1, size: "1024x1024");

// Video
var vid = await client.Video.GenerateAsync("openai/sora", "A drone shot over the ocean", durationSeconds: 5);

// Audio transcription
var tr = await client.Audio.TranscribeAsync("openai/whisper-1", File.ReadAllBytes("audio.mp3"), "audio.mp3");
Console.WriteLine(tr.Text);

// Text to speech
var speech = await client.Audio.SpeechAsync("openai/tts-1", "Bonjour le monde", voice: "alloy", format: "mp3");
await File.WriteAllBytesAsync("out.mp3", speech);
```

## Usage tracking & logging

```csharp
Console.WriteLine(client.Usage.TotalCalls);
Console.WriteLine(client.Usage.TotalPromptTokens);
client.Logger.Log("info", "Done");
Console.WriteLine(client.ToJSON());
```

## Error handling

See [rodiumai.io/docs/api/errors](https://www.rodiumai.io/docs/api/errors).

| HTTP | Exception | `ErrorCode` |
|---|---|---|
| 400 | `RodiumAiInvalidRequestException` | `missing_model`, `invalid_value`, … (`Param` points at the offending field) |
| 401 | `RodiumAiAuthenticationException` | `invalid_api_key` |
| 402 | `RodiumAiInsufficientBalanceException` | `insufficient_balance` |
| 403 | `RodiumAiPermissionException` | `insufficient_scope`, `model_not_allowed`, `api_key_quota_exceeded`, `smart_pool_empty` |
| 404 | `RodiumAiModelNotFoundException` | `model_not_found`, `profile_empty` |
| 429 | `RodiumAiRateLimitException` | `rate_limit_exceeded` (use `RetryAfter`) |
| 5xx | `RodiumAiException` | `internal_error` / `service_unavailable` / … |
| Timeout | `RodiumAiTimeoutException` | `timeout` (`Elapsed`) |
| In-band stream error | `RodiumAiException` / `RodiumAiRateLimitException` / `RodiumAiInvalidRequestException` / … | `provider_unavailable`, `rate_limit_exceeded`, … (HTTP status is `200`; `StatusCode` is `null` or `429` for `rate_limit_exceeded`) |

```csharp
using RodiumAi.Domain;

try
{
    await client.Chat.CompleteAsync("Test");
}
catch (RodiumAiRateLimitException ex)
{
    if (ex.RetryAfter is { } delay)
        await Task.Delay(delay);
}
catch (RodiumAiException ex)
{
    Console.WriteLine($"{ex.StatusCode} {ex.ErrorCode} {ex.RequestId}");
}
```

Transient `429` and `5xx` responses are retried automatically before an exception reaches your code (see [Retries and backoff](#retries-and-backoff)); `RetryAfter` is available when retries are disabled (`MaxRetries = 0`), exhausted, or reported in-band during a stream.

The API key never appears in messages, `ToString()` or serialization. Network failures, timeouts and non-SSE 200 responses are wrapped in `RodiumAiException`; explicit cancellation via `CancellationToken` is propagated as-is.

## SDK reference

| Method | Gateway route |
|---|---|
| `Chat.CompleteAsync(prompt, model?)` | `POST /v1/chat/completions` |
| `Chat.CompleteAsync(request)` | `POST /v1/chat/completions` |
| `Chat.CompleteStreamAsync(prompt, model?)` | `POST /v1/chat/completions` (`stream: true`) |
| `Chat.CompleteStreamAsync(request)` | `POST /v1/chat/completions` (`stream: true`) |
| `Models.ListAsync()` | `GET /v1/models` |
| `Models.GetAsync(id)` | `GET /v1/models/{id}` |
| `Models.ListCodingAsync()` | `GET /v1/models/coding` |
| `Wallet.GetAsync()` | `GET /v1/wallet` |
| `Pricing.GetAsync(model?)` | `GET /v1/pricing` |
| `Embeddings.CreateAsync(model, input, dimensions?)` | `POST /v1/embeddings` |
| `Images.GenerateAsync(model, prompt, ...)` | `POST /v1/images/generations` |
| `Video.GenerateAsync(model, prompt, ...)` | `POST /v1/videos/generations` |
| `Audio.TranscribeAsync(model, file, fileName)` | `POST /v1/audio/transcriptions` |
| `Audio.SpeechAsync(model, input, voice?, format?)` | `POST /v1/audio/speech` |
| `Messages.CreateAsync(model, messages, maxTokens, ...)` | `POST /v1/messages` |
| `Messages.StreamAsync(model, messages, maxTokens, ...)` | `POST /v1/messages` (`stream: true`) |
| `Responses.CreateAsync(model, input, ...)` | `POST /v1/responses` |

Options: `ApiKey`, `BaseUrl`, `DefaultModel`, `Timeout`, `MaxRetries`, `RetryBaseDelay`, `RetryMaxDelay` (see [Configuration](#configuration)).
Dependency injection: `services.AddRodiumAi(o => o.ApiKey = "...")`.

## Migration from OpenAI

```csharp
// Before (OpenAI)
// var client = new OpenAIClient(new ApiKeyCredential("sk-..."));

// After (RodiumAI)
using var client = new RodiumAiClient(o => o.ApiKey = "rd_sk_...");
var r = await client.Chat.CompleteAsync(new ChatCompletionRequest(
    "openai/gpt-4o", [ChatMessage.User("Hello!")]));
```

## Local development

Point the SDK at a local gateway:

```bash
export RODIUMAI_BASE_URL=http://localhost:8001/v1
export RODIUMAI_API_KEY=rd_sk_dev_...
```

## Tests

```bash
dotnet test
```

xUnit suite with a fake `HttpMessageHandler`: no real network calls. 57 tests covering validation, DTO mapping, SSE parsing, retry/backoff, error translation and DI composition.

## Architecture

Clean Architecture with four layers, dependencies pointing inward only.

```
RodiumAi.Sdk  (public facade, NuGet package)
     |
     v
RodiumAi.Infrastructure  (HttpClient, JSON DTOs, implementations)
     |
     v
RodiumAi.Application  (use cases, ports, options)
     |
     v
RodiumAi.Domain  (entities, exceptions, no dependencies)
```

| Layer | Role | Depends on |
|---|---|---|
| **Domain** | Business rules, pure types (`ChatRole`, `ChatMessage`, `ChatCompletion`, `ChatCompletionChunk`, `ModelInfo`), exceptions | nothing |
| **Application** | Ports (`IChatCompletionClient`, `IModelCatalog`), use cases with validation, options | Domain |
| **Infrastructure** | Implements ports with `HttpClient`, retry/backoff, SSE reader, serialization, HTTP-to-exception translation | Application |
| **SDK** | Public entry point, DI composition, `Chat` and `Models` resources | Application, Infrastructure |

### Request flow

1. The user calls `client.Chat.CompleteAsync("Hello")` or `CompleteStreamAsync("Hello")`.
2. `ChatResource` builds a `ChatCompletionRequest`.
3. `CompleteChatUseCase` validates the parameters and resolves the default model.
4. `ChatCompletionClient` (Infrastructure) converts the request to a JSON DTO and sends it through `RodiumAiHttpClient`.
5. `RodiumAiHttpClient` retries transient `429`/`5xx` failures with backoff and translates final HTTP errors into domain exceptions.
6. Non-streaming responses are deserialized into a `ChatCompletion`; streaming responses are read line by line as SSE `data:` payloads and yielded as `ChatCompletionChunk` until `[DONE]`.

## Roadmap

Version 0.4.0 covers chat, SSE streaming, retries, the enriched model catalogue, wallet, pricing, advanced chat fields, vision, three call styles, embeddings, images, video, audio, multi-choice, finer typed errors and client utilities. Planned evolutions:

- Anthropic messages, responses, network integration tests (0.5.0).

The architecture (capability-based ports, `IHttpClientFactory`, resource-based surface, extensible records) is already designed to absorb these additions without breaking the public API.

## Contributing

Issues (bug / feature request templates, labels `bug`, `enhancement`, `good first issue`, `help wanted`), small PRs with `Closes #n`, tests added and `CHANGELOG.md` updated, green CI required before merge. See [CONTRIBUTING.md](CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

SemVer versioning (`0.2.0`), changelog in Keep a Changelog format.

## License

MIT — see [LICENSE](LICENSE).