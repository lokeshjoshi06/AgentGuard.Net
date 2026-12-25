using System.Security.Cryptography;
using System.Text;
using AgentGuard.Core.Abstractions;

namespace AgentGuard.Core.Guards;

/// <summary>
/// Two-phase idempotency guard for mutating AI agent tool calls.
/// Claims a deterministic key in storage before calling the external tool,
/// passes that same key downstream, and replays the saved result on retries.
/// </summary>
public sealed class IdempotencyGuard
{
    private readonly IAgentStepStore _store;

    public IdempotencyGuard(IAgentStepStore store)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    /// <summary>
    /// Generates a deterministic SHA-256 key from (runId, stepId, toolName, payloadJson).
    /// Never use Guid.NewGuid() inside a retry loop.
    /// </summary>
    public static string BuildKey(string runId, string stepId, string toolName, string payloadJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(runId);
        ArgumentException.ThrowIfNullOrWhiteSpace(stepId);
        ArgumentException.ThrowIfNullOrWhiteSpace(toolName);

        var raw = $"{runId}|{stepId}|{toolName}|{payloadJson ?? string.Empty}";
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
        var shortHash = Convert.ToHexString(hashBytes)[..16].ToLowerInvariant();
        return $"{runId}:{stepId}:{toolName}:{shortHash}";
    }

    public async Task<GuardExecutionResult> ExecuteAsync(
        string runId,
        string stepId,
        string toolName,
        string payloadJson,
        Func<string, CancellationToken, Task<string>> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);

        var key = BuildKey(runId, stepId, toolName, payloadJson);
        var claim = await _store.TryClaimAsync(key, cancellationToken).ConfigureAwait(false);

        if (!claim.Claimed)
        {
            if (claim.Status == StepStatus.Completed)
            {
                return new GuardExecutionResult(key, Replayed: true, claim.SavedResultJson ?? string.Empty);
            }

            if (claim.Status == StepStatus.InProgress)
            {
                throw new StepInProgressException(key);
            }
        }

        try
        {
            // Forward `key` as the downstream Idempotency-Key HTTP header so retries
            // remain safe even if this process crashes before CompleteAsync runs.
            var resultJson = await action(key, cancellationToken).ConfigureAwait(false);
            await _store.CompleteAsync(key, resultJson, cancellationToken).ConfigureAwait(false);
            return new GuardExecutionResult(key, Replayed: false, resultJson);
        }
        catch (Exception ex)
        {
            await _store.FailAsync(key, ex.GetType().Name, cancellationToken).ConfigureAwait(false);
            throw;
        }
    }
}

public sealed record GuardExecutionResult(
    string IdempotencyKey,
    bool Replayed,
    string ResultJson);
