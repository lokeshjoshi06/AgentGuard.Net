using AgentGuard.Core.Abstractions;
using AgentGuard.Core.Guards;
using AgentGuard.Core.Stores;
using Xunit;

namespace AgentGuard.Core.Tests;

public class IdempotencyGuardTests
{
    [Fact]
    public void BuildKey_IsDeterministicForSameInputs()
    {
        var k1 = IdempotencyGuard.BuildKey("run-1", "step-2", "refund_order", "{\"orderId\":42}");
        var k2 = IdempotencyGuard.BuildKey("run-1", "step-2", "refund_order", "{\"orderId\":42}");
        Assert.Equal(k1, k2);
    }

    [Fact]
    public async Task ExecuteAsync_ReplaysResult_WithoutCallingActionTwice()
    {
        var store = new InMemoryAgentStepStore();
        var guard = new IdempotencyGuard(store);
        var callCount = 0;

        var first = await guard.ExecuteAsync(
            "run-1", "step-1", "refund_order", "{\"orderId\":4821}",
            (key, _) =>
            {
                callCount++;
                return Task.FromResult("{\"status\":\"refunded\"}");
            });

        var second = await guard.ExecuteAsync(
            "run-1", "step-1", "refund_order", "{\"orderId\":4821}",
            (key, _) =>
            {
                callCount++;
                return Task.FromResult("{\"status\":\"SHOULD_NOT_RUN\"}");
            });

        Assert.Equal(1, callCount);
        Assert.False(first.Replayed);
        Assert.True(second.Replayed);
        Assert.Equal(first.IdempotencyKey, second.IdempotencyKey);
        Assert.Equal("{\"status\":\"refunded\"}", second.ResultJson);
    }

    [Fact]
    public async Task ExecuteAsync_Throws_WhenStepIsAlreadyInProgress()
    {
        var store = new InMemoryAgentStepStore();
        var key = IdempotencyGuard.BuildKey("run-9", "step-1", "charge", "{}");
        await store.TryClaimAsync(key);

        var guard = new IdempotencyGuard(store);
        await Assert.ThrowsAsync<StepInProgressException>(() =>
            guard.ExecuteAsync("run-9", "step-1", "charge", "{}", (_, _) => Task.FromResult("{}")));
    }
}
