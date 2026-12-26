using RodiumAi.Domain;
using System.Net;
using Xunit;

namespace RodiumAi.Domain.UnitTests;

public class DomainTests
{
    [Fact]
    public void ChatMessage_factories_set_role_and_reject_blank()
    {
        Assert.Equal(ChatRole.User, ChatMessage.User("Bonjour").Role);
        Assert.Throws<ArgumentException>(() => ChatMessage.User("  "));
    }

    [Fact]
    public void Rate_limit_exception_exposes_status_and_retry_after()
    {
        var ex = new RodiumAiRateLimitException("too many", TimeSpan.FromSeconds(2.5), "rate_limit_exceeded", "req-1");
        Assert.Equal(HttpStatusCode.TooManyRequests, ex.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(2.5), ex.RetryAfter);
        Assert.Equal("req-1", ex.RequestId);
    }

    [Fact]
    public void Authentication_exception_is_rodiumai_exception()
    {
        var ex = new RodiumAiAuthenticationException(HttpStatusCode.Unauthorized, "bad key");
        Assert.IsAssignableFrom<RodiumAiException>(ex);
        Assert.Equal(HttpStatusCode.Unauthorized, ex.StatusCode);
    }
}
