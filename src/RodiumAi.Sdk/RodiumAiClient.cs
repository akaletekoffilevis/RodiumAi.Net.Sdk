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

    internal RodiumAiClient(CompleteChatUseCase completeChat, ListModelsUseCase listModels)
    {
        _ownedHttpClient = null;
        _completeChat = completeChat;
        _listModels = listModels;
        Chat = new ChatResource(_completeChat);
        Models = new ModelsResource(_listModels);
    }

    private RodiumAiClient(RodiumAiOptions options, HttpClient? httpClient, bool ownsHttpClient)
    {
        options.Validate();
        var owned = ownsHttpClient ? new HttpClient { Timeout = options.Timeout } : null;
        var client = httpClient ?? owned!;
        var rodiumHttp = new RodiumAiHttpClient(client, options);
        var chatClient = new ChatCompletionClient(rodiumHttp);
        var catalog = new ModelCatalog(rodiumHttp);
        _completeChat = new CompleteChatUseCase(chatClient, options, chatClient);
        _listModels = new ListModelsUseCase(catalog);
        _ownedHttpClient = owned;
        Chat = new ChatResource(_completeChat);
        Models = new ModelsResource(_listModels);
    }

    public ChatResource Chat { get; }
    public ModelsResource Models { get; }

    public void Dispose() => _ownedHttpClient?.Dispose();

    public override string ToString() => "RodiumAiClient { ApiKey = **** }";

    private static RodiumAiOptions BuildOptions(Action<RodiumAiOptions>? configure)
    {
        var options = new RodiumAiOptions();
        configure?.Invoke(options);
        return options;
    }
}