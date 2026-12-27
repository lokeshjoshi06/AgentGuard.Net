using System.Data;
using AgentGuard.Core.Abstractions;
using AgentGuard.SqlServer;
using Microsoft.Data.SqlClient;
using Xunit;

namespace AgentGuard.SqlServer.Tests;

/// <summary>
/// Integration tests backed by a real SQL Server instance.
/// Set AGENTGUARD_SQLSERVER_CONNECTION_STRING (done automatically in GitHub Actions CI).
/// </summary>
public sealed class SqlServerAgentStepStoreIntegrationTests
{
    private static string? ConnectionString =>
        Environment.GetEnvironmentVariable("AGENTGUARD_SQLSERVER_CONNECTION_STRING");

    private static SqlServerAgentStepStore CreateStore(string connectionString, TimeSpan? staleLease = null) =>
        new(new SqlServerAgentStepStoreOptions
        {
            ConnectionString = connectionString,
            DefaultTenantId = "ci-tenant",
            DefaultToolName = "ci_tool",
            StaleLeaseTimeout = staleLease ?? TimeSpan.FromMinutes(5)
        });

    [Fact]
    public async Task TryClaimAsync_ThenCompleteAsync_ReturnsSavedResult()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            return;
        }

        var store = CreateStore(ConnectionString);
        var key = $"order-refund-{Guid.NewGuid():N}";

        var first = await store.TryClaimAsync(key);
        Assert.True(first.Claimed);
        Assert.Equal(StepStatus.InProgress, first.Status);
        Assert.Null(first.SavedResultJson);

        const string payload = """{"status":"refunded","amount":499}""";
        await store.CompleteAsync(key, payload);

        var second = await store.TryClaimAsync(key);
        Assert.False(second.Claimed);
        Assert.Equal(StepStatus.Completed, second.Status);
        Assert.Equal(payload, second.SavedResultJson);
    }

    [Fact]
    public async Task TryClaimAsync_ConcurrentRace_OnlyOneWorkerWins()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            return;
        }

        var store = CreateStore(ConnectionString);
        var key = $"race-{Guid.NewGuid():N}";

        var tasks = Enumerable.Range(0, 10)
            .Select(_ => store.TryClaimAsync(key))
            .ToArray();

        var results = await Task.WhenAll(tasks);

        Assert.Equal(1, results.Count(r => r.Claimed));
        Assert.Equal(9, results.Count(r => !r.Claimed && r.Status == StepStatus.InProgress));
    }

    [Fact]
    public async Task FailAsync_MarksStepFailed_ReturnsErrorCodeOnRetry()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            return;
        }

        var store = CreateStore(ConnectionString);
        var key = $"fail-{Guid.NewGuid():N}";

        var first = await store.TryClaimAsync(key);
        Assert.True(first.Claimed);

        await store.FailAsync(key, "PAYMENT_GATEWAY_TIMEOUT");

        var second = await store.TryClaimAsync(key);
        Assert.False(second.Claimed);
        Assert.Equal(StepStatus.Failed, second.Status);
        Assert.Equal("PAYMENT_GATEWAY_TIMEOUT", second.SavedResultJson);
    }

    [Fact]
    public async Task TryClaimAsync_StaleInProgressLease_ReclaimsAtomically()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            return;
        }

        var store = CreateStore(ConnectionString, staleLease: TimeSpan.FromSeconds(10));
        var key = $"stale-{Guid.NewGuid():N}";

        var first = await store.TryClaimAsync(key);
        Assert.True(first.Claimed);

        // Simulate a crashed worker by backdating UpdatedAtUtc past the lease timeout.
        await using (var conn = new SqlConnection(ConnectionString))
        {
            await conn.OpenAsync();
            await using var cmd = new SqlCommand(
                "UPDATE dbo.AgentSteps SET UpdatedAtUtc = DATEADD(MINUTE, -10, SYSUTCDATETIME()) WHERE IdempotencyKey = @key;",
                conn);
            cmd.Parameters.Add("@key", SqlDbType.NVarChar, 200).Value = key;
            await cmd.ExecuteNonQueryAsync();
        }

        var reclaimed = await store.TryClaimAsync(key);
        Assert.True(reclaimed.Claimed);
        Assert.Equal(StepStatus.InProgress, reclaimed.Status);

        // Immediately retrying should NOT reclaim again because the lease was just refreshed.
        var third = await store.TryClaimAsync(key);
        Assert.False(third.Claimed);
        Assert.Equal(StepStatus.InProgress, third.Status);
    }
}
