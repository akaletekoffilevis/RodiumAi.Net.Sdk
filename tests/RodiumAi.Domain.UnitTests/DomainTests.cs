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

    [Fact]
    public void Invalid_request_exception_exposes_param()
    {
        var ex = new RodiumAiInvalidRequestException(HttpStatusCode.BadRequest, "bad", "invalid_value", "req-1", "model");
        Assert.IsAssignableFrom<RodiumAiException>(ex);
        Assert.Equal(HttpStatusCode.BadRequest, ex.StatusCode);
        Assert.Equal("invalid_value", ex.ErrorCode);
        Assert.Equal("req-1", ex.RequestId);
        Assert.Equal("model", ex.Param);
    }

    [Fact]
    public void Insufficient_balance_exception_is_rodiumai_exception()
    {
        var ex = new RodiumAiInsufficientBalanceException("no funds", "req-2", "insufficient_balance");
        Assert.IsAssignableFrom<RodiumAiException>(ex);
        Assert.Equal(HttpStatusCode.PaymentRequired, ex.StatusCode);
        Assert.Equal("insufficient_balance", ex.ErrorCode);
        Assert.Equal("req-2", ex.RequestId);
    }

    [Fact]
    public void Permission_exception_inherits_authentication_exception()
    {
        var ex = new RodiumAiPermissionException(HttpStatusCode.Forbidden, "forbidden", "insufficient_scope", "req-3", "model");
        Assert.IsAssignableFrom<RodiumAiAuthenticationException>(ex);
        Assert.IsAssignableFrom<RodiumAiException>(ex);
        Assert.Equal("model", ex.Param);
    }

    [Fact]
    public void Model_not_found_exception_is_rodiumai_exception()
    {
        var ex = new RodiumAiModelNotFoundException("not found", "req-4", "model_not_found");
        Assert.IsAssignableFrom<RodiumAiException>(ex);
        Assert.Equal(HttpStatusCode.NotFound, ex.StatusCode);
        Assert.Equal("model_not_found", ex.ErrorCode);
        Assert.Equal("req-4", ex.RequestId);
    }

    [Fact]
    public void Timeout_exception_exposes_elapsed()
    {
        var ex = new RodiumAiTimeoutException(TimeSpan.FromSeconds(5), "req-5");
        Assert.IsAssignableFrom<RodiumAiException>(ex);
        Assert.Equal(TimeSpan.FromSeconds(5), ex.Elapsed);
    }
}
