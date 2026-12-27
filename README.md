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
| `Timeout` | — | 60 s | HTTP request timeout |
| `MaxRetries` | — | 2 | Retries after a `429` or `5xx` response |
| `RetryBaseDelay` | — | 1 s | Base delay for exponential backoff |
| `RetryMaxDelay` | — | 60 s | Cap for backoff and `Retry-After` |

Never commit API keys or `.env` files.

## Quick start

```csharp
using RodiumAi.Sdk;

using var client = new RodiumAiClient(o => o.ApiKey = "rd_sk_...");

var response = await client.Chat.CompleteAsync("Explain RODI credits in one sentence.");
Console.WriteLine(response.Content);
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
- Errors that occur after the stream has started arrive in-band as an `error` event and throw `RodiumAiException` (or `RodiumAiRateLimitException` for `rate_limit_exceeded`). They are not retried because generation has already started.
- Dispose the enumeration early (or cancel its `CancellationToken`) to stop generation; you are billed for delivered output.

## Retries and backoff

`RodiumAiHttpClient` retries transient failures automatically before the response body or stream is consumed:

- **Retryable:** `429` (wait for `Retry-After`, capped by `RetryMaxDelay`, plus jitter) and `5xx` (exponential backoff with jitter, capped by `RetryMaxDelay`).
- **Not retryable:** all other `4xx` (bad request, auth, balance, quota), network errors, timeouts and caller cancellation. In-band stream errors are not retried either.
- `MaxRetries` defaults to `2` (three attempts total); set it to `0` to disable retries. The same `X-Request-ID` is kept across attempts.
- Retries apply to `POST` requests, so a response may be delivered more than once if a transient failure happens after the gateway processed it. Use a unique request id in your own logs for correlation.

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

Each `ModelInfo` exposes `Id`, `Provider` (from `rodiumai_provider.name`, fallback `"unknown"`) and `DisplayName`.

## Error handling

See [rodiumai.io/docs/api/errors](https://www.rodiumai.io/docs/api/errors).

| HTTP | Exception | `ErrorCode` |
|---|---|---|
| 401 / 403 | `RodiumAiAuthenticationException` | `invalid_api_key` / `permission_denied` |
| 402 | `RodiumAiException` | `insufficient_balance` |
| 404 | `RodiumAiException` | `model_not_found` |
| 429 | `RodiumAiRateLimitException` | `rate_limit_exceeded` (use `RetryAfter`) |
| 5xx | `RodiumAiException` | `internal_error` / `service_unavailable` |
| In-band stream error | `RodiumAiException` / `RodiumAiRateLimitException` | `provider_unavailable`, `rate_limit_exceeded`, … (`StatusCode` is `null`) |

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

The API key never appears in messages, `ToString()` or serialization. Network failures and timeouts are wrapped in `RodiumAiException`; explicit cancellation via `CancellationToken` is propagated as-is.

## SDK reference

| Method | Gateway route |
|---|---|
| `Chat.CompleteAsync(prompt, model?)` | `POST /v1/chat/completions` |
| `Chat.CompleteAsync(request)` | `POST /v1/chat/completions` |
| `Chat.CompleteStreamAsync(prompt, model?)` | `POST /v1/chat/completions` (`stream: true`) |
| `Chat.CompleteStreamAsync(request)` | `POST /v1/chat/completions` (`stream: true`) |
| `Models.ListAsync()` | `GET /v1/models` |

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

xUnit suite with a fake `HttpMessageHandler`: no real network calls. 52 tests covering validation, DTO mapping, SSE parsing, retry/backoff, error translation and DI composition.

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

Version 0.2.0 covers chat, SSE streaming, retries and the model catalogue. Planned evolutions:

- Embeddings, images, video, audio, Anthropic messages, responses, wallet and pricing, usage metrics.

The architecture (capability-based ports, `IHttpClientFactory`, resource-based surface, extensible records) is already designed to absorb these additions without breaking the public API.

## Contributing

Issues (bug / feature request templates, labels `bug`, `enhancement`, `good first issue`, `help wanted`), small PRs with `Closes #n`, tests added and `CHANGELOG.md` updated, green CI required before merge. See [CONTRIBUTING.md](CONTRIBUTING.md) and [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md).

SemVer versioning (`0.2.0`), changelog in Keep a Changelog format.

## License

MIT — see [LICENSE](LICENSE).