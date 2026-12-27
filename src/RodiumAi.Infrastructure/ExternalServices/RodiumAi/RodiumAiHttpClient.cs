using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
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
        _httpClient.Timeout = _options.Timeout;
        _httpClient.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _options.ResolveApiKey());
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-RodiumAI-SDK", "dotnet/0.2.0");
    }

    internal Func<int, RodiumAiException, TimeSpan>? RetryDelayProvider { get; set; }

    internal string? LastRequestId { get; private set; }

    public async Task<TResponse> SendAsync<TResponse>(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        using var response = await SendWithRetryAsync(
            method, path, body, HttpCompletionOption.ResponseContentRead, requestId, cancellationToken).ConfigureAwait(false);

        var responseRequestId = GetHeader(response.Headers, "X-Request-ID");
        var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(content))
            throw new RodiumAiException(response.StatusCode, "Reponse vide de l'API RodiumAI.", "empty_response", responseRequestId ?? requestId);

        TResponse? parsed;
        try
        {
            parsed = JsonSerializer.Deserialize<TResponse>(content, RodiumAiJson.Options);
        }
        catch (JsonException ex)
        {
            throw new RodiumAiException(response.StatusCode, "Reponse JSON invalide de l'API RodiumAI.", "invalid_json", responseRequestId ?? requestId, ex);
        }

        if (parsed is null)
            throw new RodiumAiException(response.StatusCode, "Reponse vide de l'API RodiumAI.", "empty_response", responseRequestId ?? requestId);

        return parsed;
    }

    public async IAsyncEnumerable<string> SendStreamAsync(
        HttpMethod method,
        string path,
        object? body,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        using var response = await SendWithRetryAsync(
            method, path, body, HttpCompletionOption.ResponseHeadersRead, requestId, cancellationToken).ConfigureAwait(false);

        LastRequestId = GetHeader(response.Headers, "X-Request-ID") ?? requestId;
        if (!string.Equals(response.Content.Headers.ContentType?.MediaType, "text/event-stream", StringComparison.OrdinalIgnoreCase))
            throw new RodiumAiException(response.StatusCode,
                "Le flux SSE de l'API RodiumAI est invalide (Content-Type: text/event-stream attendu).",
                "invalid_content_type", LastRequestId);

        var stream = await ReadStreamSafeAsync(response.Content, cancellationToken).ConfigureAwait(false);
        await using (stream.ConfigureAwait(false))
        using (var reader = new StreamReader(stream))
        {
            while (true)
            {
                var line = await ReadLineSafeAsync(reader, cancellationToken).ConfigureAwait(false);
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

    private async Task<Stream> ReadStreamSafeAsync(HttpContent content, CancellationToken cancellationToken)
    {
        try
        {
            return await content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException)
        {
            throw new RodiumAiException(null, "Erreur reseau lors de la lecture du flux RodiumAI.",
                "network_error", LastRequestId, ex);
        }
    }

    private async Task<string?> ReadLineSafeAsync(StreamReader reader, CancellationToken cancellationToken)
    {
        try
        {
            return await reader.ReadLineAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(ex.Message, ex, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw new RodiumAiException(null, "La requete a expire (timeout).", "timeout", LastRequestId);
        }
        catch (Exception ex) when (ex is IOException or HttpRequestException)
        {
            throw new RodiumAiException(null, "Erreur reseau lors de la lecture du flux RodiumAI.",
                "network_error", LastRequestId, ex);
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
        (exception.StatusCode is { } status && (int)status >= 500);

    private async Task<HttpResponseMessage> SendWithRetryAsync(
        HttpMethod method,
        string path,
        object? body,
        HttpCompletionOption completion,
        string requestId,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            using var request = new HttpRequestMessage(method, path.TrimStart('/'));
            request.Headers.TryAddWithoutValidation("X-Request-ID", requestId);

            if (completion == HttpCompletionOption.ResponseHeadersRead)
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));

            if (body is not null)
            {
                var json = JsonSerializer.Serialize(body, RodiumAiJson.Options);
                request.Content = new StringContent(json, Encoding.UTF8, "application/json");
            }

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
                throw new RodiumAiException(null, "La requete a expire (timeout).", "timeout");
            }
            catch (HttpRequestException ex)
            {
                throw new RodiumAiException(null, "Erreur reseau lors de l'appel a l'API RodiumAI.", "network_error", null, ex);
            }

            if (response.IsSuccessStatusCode)
                return response;

            RodiumAiException exception;
            using (response)
            {
                var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                exception = MapError(
                    response.StatusCode,
                    content,
                    GetHeader(response.Headers, "X-Request-ID"),
                    requestId,
                    ParseRetryAfter(response.Headers));
            }

            if (!IsRetryable(exception) || attempt >= _options.MaxRetries)
                throw exception;

            await Task.Delay(ComputeRetryDelay(attempt, exception), cancellationToken).ConfigureAwait(false);
        }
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
        TryExtractError(payload, out var code, out var message, out var bodyRequestId);
        var finalMessage = string.IsNullOrWhiteSpace(message)
            ? "Erreur API RodiumAI dans le flux."
            : message!;
        var finalRequestId = bodyRequestId ?? requestId;

        if (string.Equals(code, "rate_limit_exceeded", StringComparison.OrdinalIgnoreCase))
            return new RodiumAiRateLimitException(finalMessage, null, code, finalRequestId);

        return new RodiumAiException(null, finalMessage, code, finalRequestId);
    }

    private static RodiumAiException MapError(
        HttpStatusCode statusCode,
        string content,
        string? responseRequestId,
        string? generatedRequestId,
        TimeSpan? retryAfter)
    {
        TryExtractError(content, out var code, out var message, out var bodyRequestId);

        var finalRequestId = responseRequestId ?? bodyRequestId ?? generatedRequestId;
        var finalMessage = string.IsNullOrWhiteSpace(message)
            ? $"Erreur API RodiumAI (HTTP {(int)statusCode})."
            : message!;

        if (statusCode == HttpStatusCode.Unauthorized || statusCode == HttpStatusCode.Forbidden)
            return new RodiumAiAuthenticationException(statusCode, finalMessage, code, finalRequestId);

        if (statusCode == HttpStatusCode.TooManyRequests)
            return new RodiumAiRateLimitException(finalMessage, retryAfter, code ?? "rate_limit_exceeded", finalRequestId);

        return new RodiumAiException(statusCode, finalMessage, code, finalRequestId);
    }

    private static void TryExtractError(
        string content,
        out string? code,
        out string? message,
        out string? bodyRequestId)
    {
        code = null;
        message = null;
        bodyRequestId = null;

        try
        {
            using var doc = JsonDocument.Parse(content);
            var root = doc.RootElement;

            if (root.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.Object)
            {
                if (error.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.String) code = c.GetString();
                if (code is null && error.TryGetProperty("type", out var t) && t.ValueKind == JsonValueKind.String) code = t.GetString();
                if (error.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String) message = m.GetString();
                if (error.TryGetProperty("request_id", out var er) && er.ValueKind == JsonValueKind.String) bodyRequestId = er.GetString();
            }

            if (code is null && root.TryGetProperty("code", out var topCode) && topCode.ValueKind == JsonValueKind.String)
                code = topCode.GetString();
            if (message is null && root.TryGetProperty("message", out var topMsg) && topMsg.ValueKind == JsonValueKind.String)
                message = topMsg.GetString();
            if (bodyRequestId is null && root.TryGetProperty("request_id", out var topReq) && topReq.ValueKind == JsonValueKind.String)
                bodyRequestId = topReq.GetString();
        }
        catch (JsonException)
        {
        }
    }
}
