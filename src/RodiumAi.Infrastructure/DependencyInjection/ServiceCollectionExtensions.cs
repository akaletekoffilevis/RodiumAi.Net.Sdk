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
        services.AddTransient<CompleteChatUseCase>();
        services.AddTransient<ListModelsUseCase>();
        services.AddTransient<GetWalletUseCase>();
        services.AddTransient<GetPricingUseCase>();
        services.AddTransient<GetModelUseCase>();
        services.AddTransient<ListCodingModelsUseCase>();
        return services;
    }
}