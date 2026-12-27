using RodiumAi.Application;
using RodiumAi.Domain;

namespace RodiumAi.Sdk;

public sealed class RodiumAiChatBuilder
{
    private readonly RodiumAiClient _client;
    private readonly string? _model;
    private readonly double? _temperature;
    private readonly double? _topP;
    private readonly int? _maxTokens;
    private readonly string? _systemPrompt;
    private readonly IReadOnlyList<ChatTool>? _tools;
    private readonly object? _toolChoice;
    private readonly object? _responseFormat;
    private readonly object? _stop;
    private readonly int? _n;
    private readonly int? _seed;
    private readonly string? _sessionId;

    internal RodiumAiChatBuilder(RodiumAiClient client, string? model = null, double? temperature = null, double? topP = null,
        int? maxTokens = null, string? systemPrompt = null, IReadOnlyList<ChatTool>? tools = null, object? toolChoice = null,
        object? responseFormat = null, object? stop = null, int? n = null, int? seed = null, string? sessionId = null)
    {
        _client = client;
        _model = model;
        _temperature = temperature;
        _topP = topP;
        _maxTokens = maxTokens;
        _systemPrompt = systemPrompt;
        _tools = tools;
        _toolChoice = toolChoice;
        _responseFormat = responseFormat;
        _stop = stop;
        _n = n;
        _seed = seed;
        _sessionId = sessionId;
    }

    public RodiumAiChatBuilder WithModel(string model) => Clone(model: model);
    public RodiumAiChatBuilder WithTemperature(double temperature) => Clone(temperature: temperature);
    public RodiumAiChatBuilder WithTopP(double topP) => Clone(topP: topP);
    public RodiumAiChatBuilder WithMaxTokens(int maxTokens) => Clone(maxTokens: maxTokens);
    public RodiumAiChatBuilder WithSystemPrompt(string prompt) => Clone(systemPrompt: prompt);
    public RodiumAiChatBuilder WithTools(IReadOnlyList<ChatTool> tools) => Clone(tools: tools);
    public RodiumAiChatBuilder WithToolChoice(object toolChoice) => Clone(toolChoice: toolChoice);
    public RodiumAiChatBuilder WithResponseFormat(object responseFormat) => Clone(responseFormat: responseFormat);
    public RodiumAiChatBuilder WithStop(object stop) => Clone(stop: stop);
    public RodiumAiChatBuilder WithN(int n) => Clone(n: n);
    public RodiumAiChatBuilder WithSeed(int seed) => Clone(seed: seed);
    public RodiumAiChatBuilder WithSessionId(string sessionId) => Clone(sessionId: sessionId);

    private RodiumAiChatBuilder Clone(
        string? model = null, double? temperature = null, double? topP = null, int? maxTokens = null,
        string? systemPrompt = null, IReadOnlyList<ChatTool>? tools = null, object? toolChoice = null,
        object? responseFormat = null, object? stop = null, int? n = null, int? seed = null, string? sessionId = null) =>
        new(_client,
            model ?? _model,
            temperature ?? _temperature,
            topP ?? _topP,
            maxTokens ?? _maxTokens,
            systemPrompt ?? _systemPrompt,
            tools ?? _tools,
            toolChoice ?? _toolChoice,
            responseFormat ?? _responseFormat,
            stop ?? _stop,
            n ?? _n,
            seed ?? _seed,
            sessionId ?? _sessionId);

    private ChatCompletionRequest BuildRequest(string? prompt, IReadOnlyList<ChatMessage>? messages, ChatCompletionRequest? request)
    {
        if (request is not null)
        {
            return new ChatCompletionRequest(
                request.Model ?? _model,
                request.Messages,
                request.Temperature ?? _temperature,
                request.MaxTokens ?? _maxTokens,
                request.TopP ?? _topP,
                request.Stop ?? _stop,
                request.Tools ?? _tools,
                request.ToolChoice ?? _toolChoice,
                request.ResponseFormat ?? _responseFormat,
                request.N ?? _n,
                request.Seed ?? _seed,
                request.SessionId ?? _sessionId);
        }

        var builtMessages = messages is null
            ? (prompt is null ? Array.Empty<ChatMessage>() : new[] { ChatMessage.User(prompt!) })
            : messages;

        if (_systemPrompt is not null)
            builtMessages = new[] { ChatMessage.System(_systemPrompt) }.Concat(builtMessages).ToArray();

        return new ChatCompletionRequest(
            _model,
            builtMessages,
            _temperature,
            _maxTokens,
            _topP,
            _stop,
            _tools,
            _toolChoice,
            _responseFormat,
            _n,
            _seed,
            _sessionId);
    }

    public Task<ChatCompletion> CompleteAsync(string prompt, CancellationToken cancellationToken = default) =>
        _client.CompleteAsync(BuildRequest(prompt, null, null), cancellationToken);

    public Task<ChatCompletion> CompleteAsync(IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken = default) =>
        _client.CompleteAsync(BuildRequest(null, messages, null), cancellationToken);

    public Task<ChatCompletion> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default) =>
        _client.CompleteAsync(BuildRequest(null, null, request), cancellationToken);

    public IAsyncEnumerable<ChatCompletionChunk> StreamAsync(string prompt, CancellationToken cancellationToken = default) =>
        _client.StreamAsync(BuildRequest(prompt, null, null), cancellationToken);

    public IAsyncEnumerable<ChatCompletionChunk> StreamAsync(IReadOnlyList<ChatMessage> messages, CancellationToken cancellationToken = default) =>
        _client.StreamAsync(BuildRequest(null, messages, null), cancellationToken);

    public IAsyncEnumerable<ChatCompletionChunk> StreamAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default) =>
        _client.StreamAsync(BuildRequest(null, null, request), cancellationToken);
}