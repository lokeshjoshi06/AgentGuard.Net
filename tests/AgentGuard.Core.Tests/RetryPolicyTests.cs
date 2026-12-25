using System.Net;
using AgentGuard.Core.Guards;
using Xunit;

namespace AgentGuard.Core.Tests;

public class RetryPolicyTests
{
    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, false, true)]
    [InlineData(HttpStatusCode.ServiceUnavailable, false, true)]
    [InlineData(HttpStatusCode.BadGateway, false, true)]
    [InlineData(HttpStatusCode.GatewayTimeout, false, false)]
    [InlineData(HttpStatusCode.GatewayTimeout, true, true)]
    [InlineData(HttpStatusCode.BadRequest, true, false)]
    [InlineData(HttpStatusCode.Unauthorized, true, false)]
    [InlineData(HttpStatusCode.Forbidden, true, false)]
    public void ShouldRetry_ClassifiesStatusCodesSafely(HttpStatusCode code, bool hasKey, bool expected)
    {
        Assert.Equal(expected, RetryPolicy.ShouldRetry(code, hasKey));
    }

    [Fact]
    public void ComputeDelay_RespectsCapAndJitter()
    {
        var policy = new RetryPolicy(
            maxRetries: 3,
            baseDelay: TimeSpan.FromMilliseconds(500),
            maxDelay: TimeSpan.FromSeconds(4),
            randomDouble: () => 0.5);

        // attempt 0: min(4000, 500) * 0.5 = 250ms
        Assert.Equal(250, policy.ComputeDelay(0).TotalMilliseconds);
        // attempt 4: min(4000, 8000) * 0.5 = 2000ms
        Assert.Equal(2000, policy.ComputeDelay(4).TotalMilliseconds);
    }
}
