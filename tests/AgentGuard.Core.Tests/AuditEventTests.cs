using AgentGuard.Core.Guards;
using Xunit;

namespace AgentGuard.Core.Tests;

public class AuditEventTests
{
    [Fact]
    public void HashArguments_IsDeterministicLowercaseSha256()
    {
        const string payload = "{\"orderId\":4821,\"amount\":1200}";

        var h1 = AuditEvent.HashArguments(payload);
        var h2 = AuditEvent.HashArguments(payload);

        Assert.Equal(h1, h2);
        Assert.Equal(64, h1.Length);
        Assert.Equal(h1.ToLowerInvariant(), h1);
    }

    [Fact]
    public void HashArguments_HandlesNullAndEmptyEqually()
    {
        var nullHash = AuditEvent.HashArguments(null);
        var emptyHash = AuditEvent.HashArguments(string.Empty);

        Assert.Equal(emptyHash, nullHash);
        Assert.Equal(64, nullHash.Length);
    }

    [Fact]
    public void HashArguments_ChangesWhenPayloadChanges()
    {
        var h1 = AuditEvent.HashArguments("{\"orderId\":1}");
        var h2 = AuditEvent.HashArguments("{\"orderId\":2}");

        Assert.NotEqual(h1, h2);
    }

    [Fact]
    public void Create_HashesRawArgumentsWithoutStoringPlaintext()
    {
        const string secretPayload = "{\"email\":\"alice@example.com\",\"cardLast4\":\"4242\"}";
        var timestamp = new DateTimeOffset(2026, 12, 26, 2, 0, 0, TimeSpan.Zero);

        var audit = AuditEvent.Create(
            traceId: "trace-123",
            tenantId: "tenant-a",
            userId: "user-7",
            agentId: "refund-agent",
            toolName: "refund_order",
            rawArguments: secretPayload,
            decision: "allow",
            outcome: "success",
            totalTokens: 840,
            latencyMs: 145,
            idempotencyKey: "run-1:step-1:refund_order:abc",
            timestampUtc: timestamp);

        Assert.Equal(timestamp, audit.TimestampUtc);
        Assert.Equal(AuditEvent.HashArguments(secretPayload), audit.ArgumentsSha256);
        Assert.DoesNotContain("alice@example.com", audit.ArgumentsSha256);
        Assert.DoesNotContain("4242", audit.ArgumentsSha256);
    }
}
