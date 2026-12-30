# Changelog

All notable changes to this project are documented in this file.
The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/)
and this project follows [Semantic Versioning](https://semver.org/).

## [0.6.2] - 2026-12-30

### Added
- XML doc comments on key public types.
- Test helpers: `FakeRodiumAiClient` and `StubHttpMessageHandler` in `RodiumAi.Sdk.Testing`.
- Examples: RAG (embeddings + chat) and agent tools (function calling).

## [0.6.1] - 2026-12-29

### Added
- Test helpers: `FakeRodiumAiClient` and `StubHttpMessageHandler` in `RodiumAi.Sdk.Testing`.
- Polly 8.5.2 dependency available for advanced resilience.
- XML doc comments on key public types.

## [0.6.0] - 2026-12-29

### Added
- Multi-targeting: net8.0, net9.0, net10.0.
- IOptions / appsettings.json binding (`AddRodiumAi(configuration)` and `AddRodiumAi(section)`).
- ILogger integration (`RodiumAiOptions.Logger`).
- OpenTelemetry: ActivitySource and Meter (requests, errors, duration, tokens).
- Source-generated JSON (`RodiumAiJsonContext`) for AOT/trim compatibility.
- Dependabot and CodeQL workflows.
- Richer NuGet tags.

### Fixed
- FixSuggestion/DocsUrl populated for all error codes.

## [0.5.2] - 2026-12-29

### Fixed
- `FixSuggestion` and `DocsUrl` now populated for all error codes.

## [0.5.1] - 2026-12-28

### Fixed
- Anthropic error envelopes (`/v1/messages`) now mapped to typed exceptions (rate_limit, auth, invalid_request, not_found, server errors).

## [0.5.0] - 2026-12-28

### Added
- Anthropic Messages: `Messages.CreateAsync` / `StreamAsync` (`POST /v1/messages`), with system prompt, temperature, max_tokens.
- OpenAI Responses: `Responses.CreateAsync` (`POST /v1/responses`), with instructions, max_output_tokens, temperature.
- `AnthropicMessage`, `AnthropicMessageResponse`, `AnthropicUsage`, `ResponseResult` domain records.

## [0.4.0] - 2026-12-28

### Added
- Generative resources: embeddings (`Embeddings.CreateAsync`), images (`Images.GenerateAsync`), video (`Video.GenerateAsync`), audio (`Audio.TranscribeAsync`, `Audio.SpeechAsync`).
- Multi-choice support: `ChatCompletion.Choices` exposes all choices; `N` already supported.
- Finer typed errors: `RodiumAiInternalServerErrorException` (500), `RodiumAiServiceUnavailableException` (503), `RodiumAiNetworkException` (network), `RodiumAiTimeoutException` with `Elapsed`; `FixSuggestion` and `DocsUrl` on `RodiumAiException`.
- Client utilities: `UsageStats` (`Usage`), `RodiumAILogger` (`Logger`), `ToJSON()`, `LogLevel` option.
- Pass-through `audio`/`modalities` already available via `ResponseFormat`/`Tools`.

### Changed
- `RodiumAiHttpClient` now creates `RodiumAiNetworkException` for transport errors.

## [0.3.2] - 2026-12-28

### Added
- Pass-through chat fields: `MaxCompletionTokens`, `FrequencyPenalty`, `PresencePenalty`, `User`, `LogitBias`, `Logprobs`, `TopLogprobs`, `ParallelToolCalls`, `Store`, `ServiceTier`, `ReasoningEffort`.
- Enriched usage: `ChatUsage` now carries `CachedPromptTokens` and `ReasoningTokens`.

## [0.3.1] - 2026-12-27

### Fixed
- Removed the `Microsoft.Extensions.Http` 11.0.1 dependency so the package no longer forces a .NET 11 shared-framework version on .NET 10 consumers (was causing `CS1705` assembly-version mismatch). `RodiumAiHttpClient` now creates its own `HttpClient` in DI instead of using `IHttpClientFactory`.

## [0.3.0] - 2026-12-27

### Added
- Wallet (`GET /v1/wallet`) and pricing (`GET /v1/pricing`, optional `?model=`) resources and use cases, with decimal-safe amounts.
- Enriched model catalogue: `GET /v1/models/{id}` and `GET /v1/models/coding`; `ModelInfo` now carries pricing, capabilities, tier, rate limits, status, kind and profile.
- Enriched chat response: optional `CostRodi`, `Routing` (smart aliases) and `Raw` (full JSON envelope); `X-RodiumAI-Routing` exposed on streaming chunks.
- Advanced chat fields: `TopP`, `Stop`, `Tools`/`ToolChoice`, `ResponseFormat`, `N`, `Seed`, `SessionId`.
- Multimodal vision via `ChatContentPart` (`ChatTextPart`, `ChatImageUrlPart`) and `ChatMessage.Parts`.
- Finer typed errors: `RodiumAiInvalidRequestException` (400), `RodiumAiInsufficientBalanceException` (402), `RodiumAiPermissionException` (403), `RodiumAiModelNotFoundException` (404), `RodiumAiTimeoutException`; `Param` on `RodiumAiException`.
- Dedicated `StreamTimeout` option (default 10 min) for SSE; JSON calls keep using `Timeout`.
- Three call styles: flat shortcuts, immutable fluent builder (`RodiumAiChatBuilder`), OpenAI-style nested `Chat.Completions`.
- `StreamTimeout` validation; `cost_rodi` parsed defensively when the gateway supplies it.

### Changed
- `RodiumAiHttpClient` now enforces `Timeout`/`StreamTimeout` via linked cancellation tokens and sets the underlying `HttpClient.Timeout` to infinite.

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