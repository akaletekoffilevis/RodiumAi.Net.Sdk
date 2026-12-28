using Microsoft.Extensions.DependencyInjection;
using RodiumAi.Application;

namespace RodiumAi.Infrastructure;

internal static class RodiumAiInfrastructureExtensions
{
    internal static IServiceCollection AddRodiumAiInfrastructure(this IServiceCollection services)
    {
        services.AddTransient<RodiumAiHttpClient>(sp =>
        {
            var options = sp.GetRequiredService<RodiumAiOptions>();
            return new RodiumAiHttpClient(
                new HttpClient(options.HttpMessageHandler ?? new HttpClientHandler()), options);
        });
        services.AddTransient<IChatCompletionClient, ChatCompletionClient>();
        services.AddTransient<IChatStreamingClient, ChatCompletionClient>();
        services.AddTransient<IModelCatalog, ModelCatalog>();
        services.AddTransient<IWalletClient, WalletClient>();
        services.AddTransient<IPricingClient, PricingClient>();
        services.AddTransient<IModelDetailsClient, ModelDetailsClient>();
        services.AddTransient<ICodingModelsClient, CodingModelsClient>();
        services.AddTransient<IEmbeddingsClient, EmbeddingsClient>();
        services.AddTransient<IImagesClient, ImagesClient>();
        services.AddTransient<IVideoClient, VideoClient>();
        services.AddTransient<IAudioClient>(sp => new AudioClient(new HttpClient(), sp.GetRequiredService<RodiumAiOptions>()));
        services.AddTransient<IAnthropicMessagesClient, AnthropicMessagesClient>();
        services.AddTransient<IResponsesClient, ResponsesClient>();
        services.AddTransient<CompleteChatUseCase>();
        services.AddTransient<ListModelsUseCase>();
        services.AddTransient<GetWalletUseCase>();
        services.AddTransient<GetPricingUseCase>();
        services.AddTransient<GetModelUseCase>();
        services.AddTransient<ListCodingModelsUseCase>();
        services.AddTransient<CreateEmbeddingsUseCase>();
        services.AddTransient<GenerateImageUseCase>();
        services.AddTransient<GenerateVideoUseCase>();
        services.AddTransient<TranscribeUseCase>();
        services.AddTransient<SpeechUseCase>();
        services.AddTransient<CreateMessageUseCase>();
        services.AddTransient<CreateResponseUseCase>();
        return services;
    }
}