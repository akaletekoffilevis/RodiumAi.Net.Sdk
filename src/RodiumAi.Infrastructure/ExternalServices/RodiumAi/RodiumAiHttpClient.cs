using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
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
        _httpClient.DefaultRequestHeaders.TryAddWithoutValidation("X-RodiumAI-SDK", "dotnet/0.1.0");
    }

    public async Task<TResponse> SendAsync<TResponse>(
        HttpMethod method,
        string path,
        object? body,
        CancellationToken cancellationToken = default)
    {
        var requestId = Guid.NewGuid().ToString("N");
        using var request = new HttpRequestMessage(method, path.TrimStart('/'));
        request.Headers.TryAddWithoutValidation("X-Request-ID", requestId);

        if (body is not null)
        {
            var json = JsonSerializer.Serialize(body, RodiumAiJson.Options);
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        }

        HttpResponseMessage response;
        try
        {
            response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false);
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

        using (response)
        {
            var responseRequestId = response.Headers.TryGetValues("X-Request-ID", out var values)
                ? values.FirstOrDefault()
                : null;

            TimeSpan? retryAfter = null;
            if (response.Headers.TryGetValues("Retry-After", out var retryValues))
            {
                var raw = retryValues.FirstOrDefault();
                if (!string.IsNullOrWhiteSpace(raw) &&
                    double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) &&
                    seconds >= 0)
                {
                    retryAfter = TimeSpan.FromSeconds(seconds);
                }
                else if (DateTimeOffset.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var date))
                {
                    var delta = date - DateTimeOffset.UtcNow;
                    if (delta >= TimeSpan.Zero) retryAfter = delta;
                }
            }

            var content = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw MapError(response.StatusCode, content, responseRequestId, requestId, retryAfter);
            }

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
    }

    private static RodiumAiException MapError(
        HttpStatusCode statusCode,
        string content,
        string? responseRequestId,
        string? generatedRequestId,
        TimeSpan? retryAfter)
    {
        string? code = null;
        string? message = null;
        string? bodyRequestId = null;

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
}