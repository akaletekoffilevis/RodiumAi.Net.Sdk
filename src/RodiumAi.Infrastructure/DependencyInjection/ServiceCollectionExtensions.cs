using Microsoft.Extensions.DependencyInjection;
using RodiumAi.Application;

namespace RodiumAi.Infrastructure;

internal static class RodiumAiInfrastructureExtensions
{
    internal static IServiceCollection AddRodiumAiInfrastructure(this IServiceCollection services)
    {
        services.AddHttpClient<RodiumAiHttpClient>();
        services.AddTransient<IChatCompletionClient, ChatCompletionClient>();
        services.AddTransient<IChatStreamingClient, ChatCompletionClient>();
        services.AddTransient<IModelCatalog, ModelCatalog>();
        services.AddTransient<CompleteChatUseCase>();
        services.AddTransient<ListModelsUseCase>();
        return services;
    }
}