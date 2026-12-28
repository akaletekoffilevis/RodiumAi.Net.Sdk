using System.Net.Http;
using Microsoft.Extensions.DependencyInjection;
using RodiumAi.Application;
using RodiumAi.Domain;
using RodiumAi.Infrastructure;

namespace RodiumAi.Sdk;

public sealed class RodiumAiClient : IDisposable
{
    private readonly HttpClient? _ownedHttpClient;
    private readonly CompleteChatUseCase _completeChat;
    private readonly ListModelsUseCase _listModels;
    private readonly GetWalletUseCase _getWallet;
    private readonly GetPricingUseCase _getPricing;
    private readonly GetModelUseCase _getModel;
    private readonly ListCodingModelsUseCase _listCoding;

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
        ListCodingModelsUseCase listCoding)
    {
        _ownedHttpClient = null;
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
    }

    private RodiumAiClient(RodiumAiOptions options, HttpClient? httpClient, bool ownsHttpClient)
    {
        options.Validate();
        var owned = ownsHttpClient ? new HttpClient(options.HttpMessageHandler ?? new HttpClientHandler()) { Timeout = options.Timeout } : null;
        var client = httpClient ?? owned!;
        var rodiumHttp = new RodiumAiHttpClient(client, options);
        var chatClient = new ChatCompletionClient(rodiumHttp);
        var catalog = new ModelCatalog(rodiumHttp);
        var walletClient = new WalletClient(rodiumHttp);
        var pricingClient = new PricingClient(rodiumHttp);
        var modelDetailsClient = new ModelDetailsClient(rodiumHttp);
        var codingClient = new CodingModelsClient(rodiumHttp);
        _completeChat = new CompleteChatUseCase(chatClient, options, chatClient);
        _listModels = new ListModelsUseCase(catalog);
        _getWallet = new GetWalletUseCase(walletClient);
        _getPricing = new GetPricingUseCase(pricingClient);
        _getModel = new GetModelUseCase(modelDetailsClient);
        _listCoding = new ListCodingModelsUseCase(codingClient);
        _ownedHttpClient = owned;
        Chat = new ChatResource(_completeChat);
        Models = new ModelsResource(_listModels, _getModel, _listCoding);
        Wallet = new WalletResource(_getWallet);
        Pricing = new PricingResource(_getPricing);
    }

    public ChatResource Chat { get; }
    public ModelsResource Models { get; }
    public WalletResource Wallet { get; }
    public PricingResource Pricing { get; }

    // Flat shortcuts
    public Task<ChatCompletion> CompleteAsync(string prompt, string? model = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(prompt))
            throw new ArgumentException("Le prompt ne peut pas etre vide.", nameof(prompt));
        return _completeChat.ExecuteAsync(new ChatCompletionRequest(model, [ChatMessage.User(prompt)]), cancellationToken);
    }

    public Task<ChatCompletion> CompleteAsync(ChatCompletionRequest request, CancellationToken cancellationToken = default) =>
        _completeChat.ExecuteAsync(request, cancellationToken);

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

    public void Dispose() => _ownedHttpClient?.Dispose();

    public override string ToString() => "RodiumAiClient { ApiKey = **** }";

    private static RodiumAiOptions BuildOptions(Action<RodiumAiOptions>? configure)
    {
        var options = new RodiumAiOptions();
        configure?.Invoke(options);
        return options;
    }


}