using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure;

namespace RodiumAi.Sdk;

/// <summary>Standalone client for the RodiumAI API.</summary>
public sealed class RodiumAiClient : IDisposable
{
    private readonly HttpClient? _ownedHttpClient;
    private readonly CompleteChatUseCase _completeChat;
    private readonly ListModelsUseCase _listModels;
    private readonly GetWalletUseCase _getWallet;
    private readonly GetPricingUseCase _getPricing;
    private readonly GetModelUseCase _getModel;
    private readonly ListCodingModelsUseCase _listCoding;
    private readonly CreateEmbeddingsUseCase _createEmbeddings;
    private readonly GenerateImageUseCase _generateImage;
    private readonly GenerateVideoUseCase _generateVideo;
    private readonly TranscribeUseCase _transcribe;
    private readonly SpeechUseCase _speech;
    private readonly CreateMessageUseCase _createMessage;
    private readonly CreateResponseUseCase _createResponse;
    private readonly UsageStats _usage = new();
    private readonly RodiumAILogger _logger;

    public RodiumAiClient(Action<RodiumAiOptions>? configure = null)
        : this(BuildOptions(configure), null, true)
    {
    }

    public RodiumAiClient(RodiumAiOptions options)
        : this(options, null, true)
    {
    }

    public RodiumAiClient(HttpClient httpClient, RodiumAiOptions options)
        : this(options, httpClient, false)
    {
    }

    internal RodiumAiClient(
        CompleteChatUseCase completeChat,
        ListModelsUseCase listModels,
        GetWalletUseCase getWallet,
        GetPricingUseCase getPricing,
        GetModelUseCase getModel,
        ListCodingModelsUseCase listCoding,
        CreateEmbeddingsUseCase createEmbeddings,
        GenerateImageUseCase generateImage,
        GenerateVideoUseCase generateVideo,
        TranscribeUseCase transcribe,
        SpeechUseCase speech,
        CreateMessageUseCase createMessage,
        CreateResponseUseCase createResponse)
    {
        _ownedHttpClient = null;
        _createEmbeddings = createEmbeddings;
        _generateImage = generateImage;
        _generateVideo = generateVideo;
        _transcribe = transcribe;
        _speech = speech;
        _createMessage = createMessage;
        _createResponse = createResponse;
        _logger = new RodiumAILogger();
        _completeChat = completeChat;
        _listModels = listModels;
        _getWallet = getWallet;
        _getPricing = getPricing;
        _getModel = getModel;
        _listCoding = listCoding;
        Chat = new ChatResource(_completeChat);
        Models = new ModelsResource(_listModels, _getModel, _listCoding);
        Wallet = new WalletResource(_getWallet);
        Pricing = new PricingResource(_getPricing);
        Embeddings = new EmbeddingsResource(_createEmbeddings);
        Images = new ImagesResource(_generateImage);
        Video = new VideoResource(_generateVideo);
        Audio = new AudioResource(_transcribe, _speech);
        Messages = new MessagesResource(_createMessage);
        Responses = new ResponsesResource(_createResponse);
    }

    private RodiumAiClient(RodiumAiOptions options, HttpClient? httpClient, bool ownsHttpClient)
    {
        options.Validate();
        _logger = new RodiumAILogger(options.LogLevel, options.Logger);
        var key = options.ResolveApiKey();
        if (key is not null && !System.Text.RegularExpressions.Regex.IsMatch(key, "^[A-Za-z0-9@._-]+$"))
            _logger.LogAlert("invalid_api_key_format", "API key format is invalid. Expected format: rd_sk_... or rdk-...", new { });
        var owned = ownsHttpClient ? new HttpClient(options.HttpMessageHandler ?? new HttpClientHandler()) { Timeout = options.Timeout } : null;
        var client = httpClient ?? owned!;
        var rodiumHttp = new RodiumAiHttpClient(client, options);
        var chatClient = new ChatCompletionClient(rodiumHttp);
        var catalog = new ModelCatalog(rodiumHttp);
        var walletClient = new WalletClient(rodiumHttp);
        var pricingClient = new PricingClient(rodiumHttp);
        var modelDetailsClient = new ModelDetailsClient(rodiumHttp);
        var codingClient = new CodingModelsClient(rodiumHttp);
        var embeddingsClient = new EmbeddingsClient(rodiumHttp);
        var imagesClient = new ImagesClient(rodiumHttp);
        var videoClient = new VideoClient(rodiumHttp);
        var audioClient = new AudioClient(client, options);
        var anthropicClient = new AnthropicMessagesClient(rodiumHttp);
        var responsesClient = new ResponsesClient(rodiumHttp);
        _completeChat = new CompleteChatUseCase(chatClient, options, chatClient);
        _listModels = new ListModelsUseCase(catalog);
        _getWallet = new GetWalletUseCase(walletClient);
        _getPricing = new GetPricingUseCase(pricingClient);
        _getModel = new GetModelUseCase(modelDetailsClient);
        _listCoding = new ListCodingModelsUseCase(codingClient);
        _createEmbeddings = new CreateEmbeddingsUseCase(embeddingsClient);
        _generateImage = new GenerateImageUseCase(imagesClient);
        _generateVideo = new GenerateVideoUseCase(videoClient);
        _transcribe = new TranscribeUseCase(audioClient);
        _speech = new SpeechUseCase(audioClient);
        _createMessage = new CreateMessageUseCase(anthropicClient);
        _createResponse = new CreateResponseUseCase(responsesClient);
        _ownedHttpClient = owned;
        Chat = new ChatResource(_completeChat);
        Models = new ModelsResource(_listModels, _getModel, _listCoding);
        Wallet = new WalletResource(_getWallet);
        Pricing = new PricingResource(_getPricing);
        Embeddings = new EmbeddingsResource(_createEmbeddings);
        Images = new ImagesResource(_generateImage);
        Video = new VideoResource(_generateVideo);
        Audio = new AudioResource(_transcribe, _speech);
        Messages = new MessagesResource(_createMessage);
        Responses = new ResponsesResource(_createResponse);
    }

    /// <summary>Chat completions resource.</summary>
    public ChatResource Chat { get; }
    public ModelsResource Models { get; }
    public WalletResource Wallet { get; }
    public PricingResource Pricing { get; }
    public EmbeddingsResource Embeddings { get; }
    public ImagesResource Images { get; }
    public VideoResource Video { get; }
    public AudioResource Audio { get; }
    public MessagesResource Messages { get; }
    public ResponsesResource Responses { get; }

    public UsageStats Usage => _usage;
    public RodiumAILogger Logger => _logger;

    // Flat shortcuts
    public async Task<ChatCompletion> CompleteAsync(string prompt, string? model = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new ArgumentException("Le prompt ne peut pas etre vide.", nameof(prompt));
        var result = await _completeChat.ExecuteAsync(new ChatCompletionRequest(model, [ChatMessage.User(prompt)]), cancellationToken).ConfigureAwait(false);
        _usage.Record(result.Usage);
        return result;
    }

    public async Task<ChatCompletion> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default)
    {
        var result = await _completeChat.ExecuteAsync(request, cancellationToken).ConfigureAwait(false);
        _usage.Record(result.Usage);
        return result;
    }

    public IAsyncEnumerable<ChatCompletionChunk> StreamAsync(string prompt, string? model = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new ArgumentException("Le prompt ne peut pas etre vide.", nameof(prompt));
        return _completeChat.StreamAsync(new ChatCompletionRequest(model, [ChatMessage.User(prompt)]), cancellationToken);
    }

    public IAsyncEnumerable<ChatCompletionChunk> StreamAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default) =>
        _completeChat.StreamAsync(request, cancellationToken);

    public Task<WalletInfo> WalletAsync(CancellationToken cancellationToken = default) =>
        _getWallet.ExecuteAsync(cancellationToken);

    public Task<IReadOnlyList<PricingEntry>> PricingAsync(string? model = null, CancellationToken cancellationToken = default) =>
        _getPricing.ExecuteAsync(model, cancellationToken);

    public Task<ModelInfo> ModelInfoAsync(string id, CancellationToken cancellationToken = default) =>
        _getModel.ExecuteAsync(id, cancellationToken);

    public Task<IReadOnlyList<ModelInfo>> CodingModelsAsync(CancellationToken cancellationToken = default) =>
        _listCoding.ExecuteAsync(cancellationToken);

    // Fluent builder entry
    public RodiumAiChatBuilder WithModel(string model) => new(this, model);
    public RodiumAiChatBuilder Model(string model) => WithModel(model);

    public object ToJSON() => new
    {
        Timeout = (object?)null,
        MaxRetries = (object?)null,
        ApiKey = "****",
    };

    public void Dispose() => _ownedHttpClient?.Dispose();

    public override string ToString() => "RodiumAiClient { ApiKey = **** }";

    private static RodiumAiOptions BuildOptions(Action<RodiumAiOptions>? configure)
    {
        var options = new RodiumAiOptions();
        configure?.Invoke(options);
        return options;
    }


}