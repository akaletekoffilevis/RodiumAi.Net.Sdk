using RodiumAi.Application;
using Xunit;

namespace RodiumAi.Application.UnitTests;

public class RodiumAiOptionsTests
{
    [Fact]
    public void Options_resolve_env_fallbacks_without_overriding_explicit_values()
    {
        Environment.SetEnvironmentVariable("RODIUMAI_API_KEY", "env-key");
        Environment.SetEnvironmentVariable("RODIUMAI_BASE_URL", "https://env.example/v1");
        Environment.SetEnvironmentVariable("RODIUMAI_DEFAULT_MODEL", "env/model");
        try
        {
            var fromEnv = new RodiumAiOptions();
            Assert.Equal("env-key", fromEnv.ResolveApiKey());
            Assert.Equal("https://env.example/v1", fromEnv.BaseUrl);
            Assert.Equal("env/model", fromEnv.DefaultModel);

            var explicitOpts = new RodiumAiOptions
            {
                ApiKey = "explicit-key",
                BaseUrl = "https://explicit.example/v1",
                DefaultModel = "explicit/model",
            };
            Assert.Equal("explicit-key", explicitOpts.ResolveApiKey());
            Assert.Equal("https://explicit.example/v1", explicitOpts.BaseUrl);
            Assert.Equal("explicit/model", explicitOpts.DefaultModel);
        }
        finally
        {
            Environment.SetEnvironmentVariable("RODIUMAI_API_KEY", null);
            Environment.SetEnvironmentVariable("RODIUMAI_BASE_URL", null);
            Environment.SetEnvironmentVariable("RODIUMAI_DEFAULT_MODEL", null);
        }
    }

    [Fact]
    public void Options_validate_rejects_missing_or_injected_key()
    {
        foreach (var key in new[] { "", "   ", "rdk-a\r\nX: y", "rdk-a\0b" })
        {
            var opts = new RodiumAiOptions { ApiKey = key };
            Assert.Throws<InvalidOperationException>(() => opts.Validate());
        }
        var http = new RodiumAiOptions { ApiKey = "rd_sk_test", BaseUrl = "http://api.rodiumai.io/v1" };
        Assert.Throws<InvalidOperationException>(() => http.Validate());
        var zero = new RodiumAiOptions { ApiKey = "rd_sk_test", Timeout = TimeSpan.Zero };
        Assert.Throws<InvalidOperationException>(() => zero.Validate());
    }

    [Fact]
    public void Options_validate_rejects_invalid_retry_settings()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new RodiumAiOptions { ApiKey = "rd_sk_test", MaxRetries = -1 }.Validate());
        Assert.Throws<InvalidOperationException>(() =>
            new RodiumAiOptions { ApiKey = "rd_sk_test", RetryBaseDelay = TimeSpan.Zero }.Validate());
        Assert.Throws<InvalidOperationException>(() =>
            new RodiumAiOptions { ApiKey = "rd_sk_test", RetryMaxDelay = TimeSpan.FromMilliseconds(100) }.Validate());

        var defaults = new RodiumAiOptions { ApiKey = "rd_sk_test" };
        Assert.Equal(2, defaults.MaxRetries);
        Assert.Equal(TimeSpan.FromSeconds(1), defaults.RetryBaseDelay);
        Assert.Equal(TimeSpan.FromSeconds(60), defaults.RetryMaxDelay);
        defaults.Validate();
    }

    [Fact]
    public void StreamTimeout_defaults_to_10_minutes()
    {
        var opts = new RodiumAiOptions { ApiKey = "rd_sk_test" };
        Assert.Equal(TimeSpan.FromMinutes(10), opts.StreamTimeout);
    }

    [Fact]
    public void StreamTimeout_must_be_positive()
    {
        Assert.Throws<InvalidOperationException>(() =>
            new RodiumAiOptions { ApiKey = "rd_sk_test", StreamTimeout = TimeSpan.Zero }.Validate());
    }
}
