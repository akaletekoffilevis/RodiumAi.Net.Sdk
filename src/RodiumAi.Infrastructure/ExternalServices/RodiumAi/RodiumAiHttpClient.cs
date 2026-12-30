using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Polly;
using Polly.Retry;
using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Infrastructure;

internal sealed class RodiumAiHttpClient
{
    private readonly HttpClient _httpClient;
    private readonly RodiumAiOptions _options;

    public RodiumAiHttpClient(HttpClient httpClient, RodiumAiOptions options)
    {
        _httpClient = httpClient;
        _options = options;
        _options.Validate();

        if (!Uri.TryCreate(_options.BaseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Host != "localhost"))
            throw new InvalidOperationException("BaseUrl doit etre une URL HTTPS (http://localhost autorise).");

        _httpClient.BaseAddress = uri;
        _httpClient.Timeout = System.Threading.Timeout.InfiniteTimeSpan;
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _options.ResolveApiKey());
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-RodiumAI-SDK", "dotnet/0.6.1");
    }

    internal Func<int, RodiumAiException, TimeSpan>? RetryDelayProvider { get; set; }

    internal string? LastRequestId { get; private set; }

    internal RoutingInfo? LastRouting { get; private set; }

    internal string? LastSelectedModel { get; private set; }

    public async Task<TResponse> SendAsync<TResponse>(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken = default)
    {
        var (value, _) = await SendWithRawAsync<TResponse>(method, path, body, cancellationToken).ConfigureAwait(false);
        return value;
    }

    public async Task<(TResponse Value, JsonElement Raw)> SendWithRawAsync<TResponse>(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken = default)
    {
        using var activity = RodiumAiTelemetry.ActivitySource.StartActivity($"rodiumai {method.Method} {path}", ActivityKind.Client);
        var sw = Stopwatch.StartNew();
        RodiumAiTelemetry.RequestCounter.Add(1, new KeyValuePair<string, object?>("path", path));

        var requestId = Guid.NewGuid().ToString("N");
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(_options.Timeout);

        using var response = await SendWithRetryAsync(
            method, path, body, HttpCompletionOption.ResponseContentRead, requestId, cts.Token).ConfigureAwait(false);

        var responseRequestId = GetHeader(response.Headers, "X-Request-ID");
        var content = await response.Content.ReadAsStringAsync(cts.Token).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(content))
            throw new RodiumAiException(response.StatusCode, "Reponse vide de l'API RodiumAI.", "empty_response", responseRequestId ?? requestId);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(content);
        }
        catch (JsonException ex)
        {
            throw new RodiumAiException(response.StatusCode, "Reponse JSON invalide de l'API RodiumAI.", "invalid_json", responseRequestId ?? requestId, ex);
        }

        using (document)
        {
            var raw = document.RootElement.Clone();

            TResponse? parsed;
            try
            {
                parsed = document.RootElement.Deserialize<TResponse>(RodiumAiJson.Options);
            }
            catch (JsonException ex)
            {
                throw new RodiumAiException(response.StatusCode, "Reponse JSON invalide de l'API RodiumAI.", "invalid_json", responseRequestId ?? requestId, ex);
            }

            if (parsed is null)
                throw new RodiumAiException(response.StatusCode, "Reponse vide de l'API RodiumAI.", "empty_response", responseRequestId ?? requestId);

            return (parsed, raw);
        }
    }

    public async IAsyncEnumerable<string> SendStreamAsync(
        HttpMethod method,
        string path,
        object? body,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(_options.StreamTimeout);

        HttpResponseMessage response;
        try
        {
            response = await SendWithRetryAsync(
                method, path, body, HttpCompletionOption.ResponseHeadersRead, requestId, cts.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            throw new RodiumAiTimeoutException(_options.StreamTimeout, requestId);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }

        LastRequestId = GetHeader(response.Headers, "X-Request-ID") ?? requestId;
        LastRouting = RoutingInfo.FromString(GetHeader(response.Headers, "X-RodiumAI-Routing"));
        LastSelectedModel = GetHeader(response.Headers, "X-RodiumAI-Selected-Model");

        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
            throw new RodiumAiException(response.StatusCode,
                "Le flux SSE de l'API RodiumAI est invalide (Content-Type: text/event-stream attendu).",
                "invalid_content_type", LastRequestId);

        Stream stream;
        try
        {
            stream = await response.Content.ReadAsStreamAsync(cts.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException)
        {
            throw new RodiumAiNetworkException("Erreur reseau lors de la lecture du flux RodiumAI.", ex, LastRequestId);
        }

        await using (stream.ConfigureAwait(false))
        using (response)
        using (var reader = new StreamReader(stream))
        {
            while (true)
            {
                string? line;
                try
                {
                    line = await reader.ReadLineAsync(cts.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cts.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
                {
                    throw new RodiumAiTimeoutException(_options.StreamTimeout, LastRequestId);
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw new OperationCanceledException(cancellationToken);
                }
                catch (Exception ex) when (ex is IOException or HttpRequestException)
                {
                    throw new RodiumAiNetworkException("Erreur reseau lors de la lecture du flux RodiumAI.", ex, LastRequestId);
                }

                if (line is null) yield break;

                var trimmed = line.TrimStart();
                if (!trimmed.StartsWith("data:", StringComparison.Ordinal)) continue;

                var payload = trimmed["data:".Length..].Trim();
                if (payload == "[DONE]") yield break;
                if (payload.Length == 0) continue;

                yield return payload;
            }
        }
    }

    internal TimeSpan ComputeRetryDelay(int attempt, RodiumAiException exception)
    {
        if (RetryDelayProvider is { } provider)
            return provider(attempt, exception);

        TimeSpan delay;
        if (exception is RodiumAiRateLimitException { RetryAfter: { } retryAfter } && retryAfter > TimeSpan.Zero)
        {
            delay = retryAfter > _options.RetryMaxDelay ? _options.RetryMaxDelay : retryAfter;
        }
        else
        {
            var seconds = _options.RetryBaseDelay.TotalSeconds * Math.Pow(2, attempt);
            delay = TimeSpan.FromSeconds(Math.Min(_options.RetryMaxDelay.TotalSeconds, seconds));
        }

        return delay + TimeSpan.FromMilliseconds(Random.Shared.Next(0, 251));
    }

    private static bool IsRetryable(RodiumAiException exception) =>
        exception.StatusCode == HttpStatusCode.TooManyRequests ||
        (exception.StatusCode is { } status && (int)status >= 500) ||
        string.Equals(exception.ErrorCode, "network_error", StringComparison.Ordinal);

    private async Task<HttpResponseMessage> SendWithRetryAsync(
        HttpMethod method,
        string path,
        object? body,
        HttpCompletionOption completion,
        string requestId,
        CancellationToken cancellationToken)
    {
        var jsonBody = body is null ? null : JsonSerializer.Serialize(body, RodiumAiJson.Options);

        var pipeline = new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddRetry(new RetryStrategyOptions<HttpResponseMessage>
            {
                MaxRetryAttempts = Math.Max(1, _options.MaxRetries),
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                    .Handle<HttpRequestException>()
                    .Handle<RodiumAiException>(ex => _options.MaxRetries > 0 && IsRetryable(ex))
                    .Handle<OperationCanceledException>(ex => _options.MaxRetries > 0 && !cancellationToken.IsCancellationRequested),
                DelayGenerator = args =>
                {
                    RodiumAiException? rae = args.Outcome.Exception as RodiumAiException;
                    if (rae is null && args.Outcome.Exception is HttpRequestException hex)
                        rae = new RodiumAiNetworkException("Erreur reseau.", hex);
                    if (rae is not null)
                    {
                        if (RetryDelayProvider is { } provider)
                            return ValueTask.FromResult<TimeSpan?>(provider(args.AttemptNumber, rae));
                        return ValueTask.FromResult<TimeSpan?>(ComputeRetryDelay(args.AttemptNumber, rae));
                    }
                    return ValueTask.FromResult<TimeSpan?>(TimeSpan.Zero);
                },
                OnRetry = _ => ValueTask.CompletedTask,
            })
            .Build();

        return await pipeline.ExecuteAsync(async _ =>
        {
            using var request = new HttpRequestMessage(method, path.TrimStart('/'));
            request.Headers.TryAddWithoutValidation("X-Request-ID", requestId);

            if (completion == HttpCompletionOption.ResponseHeadersRead)
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

            if (jsonBody is not null)
                request.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            HttpResponseMessage response;
            try
            {
                response = await _httpClient.SendAsync(request, completion, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException(ex.Message, ex, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw new RodiumAiTimeoutException(_options.Timeout);
            }
            catch (HttpRequestException ex)
            {
                throw new RodiumAiNetworkException("Erreur reseau lors de l'appel a l'API RodiumAI.", ex);
            }

            if (response.IsSuccessStatusCode)
                return response;

            using (response)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                throw MapError(
                    response.StatusCode,
                    content,
                    GetHeader(response.Headers, "X-Request-ID"),
                    requestId,
                    ParseRetryAfter(response.Headers));
            }
        }, CancellationToken.None).ConfigureAwait(false);
    }

    private static string? GetHeader(HttpResponseHeaders headers, string name) =>
        headers.TryGetValues(name, out var values) ? values.FirstOrDefault() : null;

    private static TimeSpan? ParseRetryAfter(HttpResponseHeaders headers)
    {
        if (!headers.TryGetValues("Retry-After", out var values)) return null;
        var raw = values.FirstOrDefault();
        if (!string.IsNullOrWhiteSpace(raw) &&
            double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) &&
            double.IsFinite(seconds) &&
            seconds >= 0 &&
            seconds <= TimeSpan.MaxValue.TotalSeconds)
        {
            return TimeSpan.FromSeconds(seconds);
        }
        if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
        {
            var delta = date - DateTimeOffset.UtcNow;
            if (delta >= TimeSpan.Zero) return delta;
        }
        return null;
    }

    internal static RodiumAiException MapStreamError(string payload, string? requestId)
    {
        TryExtractError(payload, out var code, out var message, out var bodyRequestId, out var param);
        var finalMessage = string.IsNullOrWhiteSpace(message)
            ? "Erreur API RodiumAI dans le flux."
            : message!;
        var finalRequestId = bodyRequestId ?? requestId;

        if (string.Equals(code, "rate_limit_exceeded", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "rate_limit_error", StringComparison.OrdinalIgnoreCase))
            return new RodiumAiRateLimitException(finalMessage, null, code, finalRequestId, FixSuggestionAndDocs(code, null).FixSuggestion, FixSuggestionAndDocs(code, null).DocsUrl);

        if (string.Equals(code, "internal_error", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "api_error", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "overloaded_error", StringComparison.OrdinalIgnoreCase))
            return new RodiumAiInternalServerErrorException(finalMessage, finalRequestId, code);

        if (code is "service_unavailable" or "model_unavailable" or "pricing_unavailable" or "billing_unavailable" or "upstream_unsupported")
            return new RodiumAiServiceUnavailableException(finalMessage, finalRequestId, code);

        if (string.Equals(code, "invalid_request_error", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "invalid_request", StringComparison.OrdinalIgnoreCase))
            return new RodiumAiInvalidRequestException(null, finalMessage, code, finalRequestId, param);

        if (string.Equals(code, "authentication_error", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(code, "permission_error", StringComparison.OrdinalIgnoreCase))
            return new RodiumAiAuthenticationException(HttpStatusCode.Unauthorized, finalMessage, code, finalRequestId, param);

        if (string.Equals(code, "not_found_error", StringComparison.OrdinalIgnoreCase))
            return new RodiumAiModelNotFoundException(finalMessage, finalRequestId, code);

        return MapByCode(null, code, finalMessage, finalRequestId, param);
    }

    private static RodiumAiException MapError(
        HttpStatusCode statusCode,
        string content,
        string? responseRequestId,
        string? generatedRequestId,
        TimeSpan? retryAfter)
    {
        TryExtractError(content, out var code, out var message, out var bodyRequestId, out var param);

        var finalRequestId = responseRequestId ?? bodyRequestId ?? generatedRequestId;
        var finalMessage = string.IsNullOrWhiteSpace(message)
            ? $"Erreur API RodiumAI (HTTP {(int)statusCode})."
            : message!;

        return MapByCode(statusCode, code, finalMessage, finalRequestId, param, retryAfter);
    }

    private static RodiumAiException MapByCode(
        HttpStatusCode? statusCode,
        string? code,
        string finalMessage,
        string? requestId,
        string? param,
        TimeSpan? retryAfter = null)
    {
        var (fixSuggestion, docsUrl) = FixSuggestionAndDocs(code, statusCode);

        if (statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden)
        {
            if (statusCode == HttpStatusCode.Forbidden)
            {
                if (code is "insufficient_scope" or "model_not_allowed" or "api_key_quota_exceeded" or "smart_pool_empty")
                    return new RodiumAiPermissionException(HttpStatusCode.Forbidden, finalMessage, code, requestId, param, fixSuggestion, docsUrl);
            }
            return new RodiumAiAuthenticationException(statusCode.Value, finalMessage, code, requestId, param, fixSuggestion, docsUrl);
        }

        if (statusCode == HttpStatusCode.TooManyRequests)
            return new RodiumAiRateLimitException(finalMessage, retryAfter, code ?? "rate_limit_exceeded", requestId, fixSuggestion, docsUrl);

        if (statusCode == HttpStatusCode.BadRequest)
            return new RodiumAiInvalidRequestException(statusCode, finalMessage, code, requestId, param, fixSuggestion, docsUrl);

        if (statusCode == HttpStatusCode.PaymentRequired)
            return new RodiumAiInsufficientBalanceException(finalMessage, requestId, code, fixSuggestion, docsUrl);

        if (statusCode == HttpStatusCode.NotFound)
        {
            if (code is "model_not_found" or "profile_empty")
                return new RodiumAiModelNotFoundException(finalMessage, requestId, code, fixSuggestion, docsUrl);
        }

        if (statusCode == HttpStatusCode.InternalServerError)
            return new RodiumAiInternalServerErrorException(finalMessage, requestId, code, fixSuggestion, docsUrl);

        if (statusCode == HttpStatusCode.ServiceUnavailable)
            return new RodiumAiServiceUnavailableException(finalMessage, requestId, code, fixSuggestion, docsUrl);

        return new RodiumAiException(statusCode, finalMessage, code, requestId, null, param, fixSuggestion, docsUrl);
    }

    private static (string? FixSuggestion, string? DocsUrl) FixSuggestionAndDocs(string? code, HttpStatusCode? statusCode)
    {
        return code switch
        {
            "invalid_api_key" => ("Check your API key at https://rodiumai.io/dashboard", "https://docs.rodiumai.io/api-keys"),
            "insufficient_balance" => ("Top up your wallet at https://rodiumai.io/wallet", "https://docs.rodiumai.io/billing"),
            "insufficient_scope" => ("Add the required scope to your API key.", "https://docs.rodiumai.io/permissions"),
            "model_not_allowed" => ("Add the model to your key's allow-list.", "https://docs.rodiumai.io/permissions"),
            "api_key_quota_exceeded" => ("Raise or remove the key's monthly quota.", "https://docs.rodiumai.io/permissions"),
            "smart_pool_empty" => ("Widen allowed_models or call a concrete model.", "https://docs.rodiumai.io/smart"),
            "model_not_found" => ("List valid ids with GET /v1/models", "https://docs.rodiumai.io/models"),
            "profile_empty" => ("Widen allowed_models or call a concrete model.", "https://docs.rodiumai.io/smart"),
            "rate_limit_exceeded" or "rate_limit_error" => ("Retry after the suggested delay.", "https://docs.rodiumai.io/rate-limits"),
            "missing_model" => ("Pass a catalogue id such as openai/gpt-4o-mini.", "https://docs.rodiumai.io/api-reference"),
            "invalid_value" => ("Fix the malformed value (see param).", "https://docs.rodiumai.io/api-reference"),
            "internal_error" or "api_error" or "overloaded_error" => ("Retry with backoff; contact support if it persists.", "https://docs.rodiumai.io/troubleshooting"),
            "service_unavailable" or "model_unavailable" or "pricing_unavailable" or "billing_unavailable" or "upstream_unsupported" => ("Retry later or switch model.", "https://docs.rodiumai.io/troubleshooting"),
            "timeout" => ("Check your network or increase the timeout.", "https://docs.rodiumai.io/timeouts"),
            "network_error" => ("Check your internet connection and firewall.", "https://docs.rodiumai.io/troubleshooting"),
            _ => ("If the problem persists, contact support.", "https://docs.rodiumai.io/api-reference"),
        };
    }

    private static void TryExtractError(
        string content,
        out string? code,
        out string? message,
        out string? bodyRequestId,
        out string? param)
    {
        code = null;
        message = null;
        bodyRequestId = null;
        param = null;

        try
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
            {
                if (error.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String) code = c.GetString();
                if (code is null && error.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String) code = t.GetString();
                if (error.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String) message = m.GetString();
                if (error.TryGetProperty("param", out var p) && p.ValueKind == JsonValueKind.String) param = p.GetString();
                if (error.TryGetProperty("request_id", out var er) && er.ValueKind == JsonValueKind.String) bodyRequestId = er.GetString();
            }

            if (code is null && root.TryGetProperty("code", out var topCode) && topCode.ValueKind == JsonValueKind.String)
                code = topCode.GetString();
            if (message is null && root.TryGetProperty("message", out var topMsg) && topMsg.ValueKind == JsonValueKind.String)
                message = topMsg.GetString();
            if (param is null && root.TryGetProperty("param", out var topParam) && topParam.ValueKind == JsonValueKind.String)
                param = topParam.GetString();
            if (bodyRequestId is null && root.TryGetProperty("request_id", out var topReq) && topReq.ValueKind == JsonValueKind.String)
                bodyRequestId = topReq.GetString();
        }
        catch (JsonException)
        {
        }
    }
}