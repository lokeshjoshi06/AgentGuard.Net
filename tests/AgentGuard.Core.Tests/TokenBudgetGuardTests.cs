using AgentGuard.Core.Abstractions;
using AgentGuard.Core.Guards;
using Xunit;

namespace AgentGuard.Core.Tests;

public class TokenBudgetGuardTests
{
    [Fact]
    public void RecordToolHop_ThrowsWhenMaxExceeded()
    {
        var guard = new TokenBudgetGuard(new TokenBudgetOptions(MaxToolHops: 2));
        guard.RecordToolHop("search");
        guard.RecordToolHop("get_order");

        Assert.Throws<BudgetExceededException>(() => guard.RecordToolHop("refund_order"));
    }

    [Fact]
    public void RecordTokenUsage_ThrowsWhenRunCapExceeded()
    {
        var guard = new TokenBudgetGuard(new TokenBudgetOptions(MaxTokensPerRun: 1000));
        guard.RecordTokenUsage(400, 300);

        Assert.Throws<BudgetExceededException>(() => guard.RecordTokenUsage(200, 200));
    }

    [Fact]
    public void RecordToolFailure_ThrowsOnConsecutiveFailures_AndResetsOnSuccess()
    {
        var guard = new TokenBudgetGuard(new TokenBudgetOptions(MaxConsecutiveToolFailures: 2));
        guard.RecordToolFailure("refund_order");
        guard.RecordToolSuccess("refund_order");
        guard.RecordToolFailure("refund_order");

        Assert.Throws<BudgetExceededException>(() => guard.RecordToolFailure("refund_order"));
    }
}
