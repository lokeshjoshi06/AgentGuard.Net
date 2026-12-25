using System.Security.Cryptography;
using System.Text;

namespace AgentGuard.Core.Guards;

/// <summary>
/// Structured audit entry for every AI agent tool call.
/// Stores a SHA-256 hash of arguments instead of raw PII or secrets.
/// </summary>
public sealed record AuditEvent(
    DateTimeOffset TimestampUtc,
    string TraceId,
    string TenantId,
    string UserId,
    string AgentId,
    string ToolName,
    string ArgumentsSha256,
    string Decision,
    string Outcome,
    int TotalTokens,
    long LatencyMs,
    string? IdempotencyKey = null)
{
    public static string HashArguments(string rawArguments)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(rawArguments ?? string.Empty));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
