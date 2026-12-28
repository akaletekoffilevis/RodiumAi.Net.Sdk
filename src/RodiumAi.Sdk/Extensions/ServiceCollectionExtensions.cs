using Microsoft.Extensions.DependencyInjection;
using RodiumAi.Application;
using RodiumAi.Infrastructure;
using RodiumAi.Sdk;

namespace Microsoft.Extensions.DependencyInjection;

public static class RodiumAiServiceCollectionExtensions
{
    public static IServiceCollection AddRodiumAi(
        this IServiceCollection services,
        Action<RodiumAiOptions>? configure = null)
    {
        var options = new RodiumAiOptions();
        configure?.Invoke(options);
        options.Validate();

        services.AddSingleton(options);
        services.AddRodiumAiInfrastructure();
        services.AddSingleton<RodiumAiClient>(sp => new RodiumAiClient(
            sp.GetRequiredService<CompleteChatUseCase>(),
            sp.GetRequiredService<ListModelsUseCase>(),
            sp.GetRequiredService<GetWalletUseCase>(),
            sp.GetRequiredService<GetPricingUseCase>(),
            sp.GetRequiredService<GetModelUseCase>(),
            sp.GetRequiredService<ListCodingModelsUseCase>(),
            sp.GetRequiredService<CreateEmbeddingsUseCase>(),
            sp.GetRequiredService<GenerateImageUseCase>(),
            sp.GetRequiredService<GenerateVideoUseCase>(),
            sp.GetRequiredService<TranscribeUseCase>(),
            sp.GetRequiredService<SpeechUseCase>(),
            sp.GetRequiredService<CreateMessageUseCase>(),
            sp.GetRequiredService<CreateResponseUseCase>()));
        return services;
    }
}