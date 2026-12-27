# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and this project follows [Semantic Versioning](https://semver.org/).

## [0.2.0] - 2026-12-27

### Added

- SSE streaming for chat completions (`Chat.CompleteStreamAsync`) returning `IAsyncEnumerable<ChatCompletionChunk>` with delta content, finish reason and final usage-only chunk.
- Automatic retry with exponential backoff, jitter and `Retry-After` handling for `429` and `5xx` responses, configured via `MaxRetries`, `RetryBaseDelay` and `RetryMaxDelay`.
- In-band stream error translation to typed domain exceptions (`RodiumAiException`, `RodiumAiRateLimitException`).
- Documentation for streaming, retries, cancellation and updated SDK reference.

### Changed

- Package description and README examples in English; corrected chat parameter documentation.
- Streaming lives behind a separate `IChatStreamingClient` port so `IChatCompletionClient` and the `CompleteChatUseCase` constructor remain source-compatible with 0.1.0.
- SSE responses must declare `Content-Type: text/event-stream`; malformed `Retry-After` headers are ignored safely.
- `X-RodiumAI-SDK` header now reports `dotnet/0.2.0`.

## [0.1.0] - 2026-12-26

### Added

- Simple and full chat completion (`Chat.CompleteAsync`), with multiple messages, temperature and `MaxTokens`.
- Available models listing (`Models.ListAsync`) with provider.
- Configuration via options or environment variables (`RODIUMAI_API_KEY`, `RODIUMAI_BASE_URL`, `RODIUMAI_DEFAULT_MODEL`), base URL and timeout.
- Typed errors: `RodiumAiAuthenticationException` (401/403), `RodiumAiRateLimitException` (429, with `RetryAfter`), `RodiumAiException` (other codes, `StatusCode`, `ErrorCode`, `RequestId`).
- Dependency injection integration (`AddRodiumAi`) compatible with ASP.NET Core.
- Standalone usage via `RodiumAiClient`.
- Clean Architecture with four layers (Domain, Application, Infrastructure, SDK) and the `RodiumAi.Sdk` NuGet package.
- xUnit test suite with a fake `HttpMessageHandler` (no real network calls).