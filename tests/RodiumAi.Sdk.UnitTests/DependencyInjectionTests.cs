using Microsoft.Extensions.DependencyInjection;
using RodiumAi.Application;
using RodiumAi.Sdk;
using Xunit;

namespace RodiumAi.Sdk.UnitTests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddRodiumAi_throws_when_api_key_missing()
    {
        Environment.SetEnvironmentVariable("RODIUMAI_API_KEY", null);
        try
        {
            var services = new ServiceCollection();
            Assert.Throws<InvalidOperationException>(() => services.AddRodiumAi());
        }
        finally
        {
            Environment.SetEnvironmentVariable("RODIUMAI_API_KEY", null);
        }
    }

    [Fact]
    public void AddRodiumAi_resolves_client_and_uses_configured_options()
    {
        var services = new ServiceCollection();
        services.AddRodiumAi(o => o.ApiKey = "rd_sk_test");
        var provider = services.BuildServiceProvider();
        var client = provider.GetRequiredService<RodiumAiClient>();
        Assert.NotNull(client);
        var options = provider.GetRequiredService<RodiumAiOptions>();
        Assert.Equal("rd_sk_test", options.ApiKey);
        Assert.Equal("https://api.rodiumai.io/v1", options.BaseUrl);
        Assert.Equal("openai/gpt-4o", options.DefaultModel);
        Assert.Equal(TimeSpan.FromSeconds(60), options.Timeout);
    }
}
