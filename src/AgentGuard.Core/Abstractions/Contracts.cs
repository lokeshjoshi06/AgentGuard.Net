namespace AgentGuard.Core.Abstractions;

public enum StepStatus
{
    InProgress = 1,
    Completed = 2,
    Failed = 3
}

public sealed record StepClaimResult(
    bool Claimed,
    StepStatus Status,
    string? SavedResultJson = null);

public interface IAgentStepStore
{
    /// <summary>
    /// Atomically attempts to claim a step key with IN_PROGRESS status.
    /// Implement with a UNIQUE constraint insert in production databases (never check-then-insert).
    /// </summary>
    Task<StepClaimResult> TryClaimAsync(string idempotencyKey, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a previously claimed step as COMPLETED and stores its serialized response.
    /// </summary>
    Task CompleteAsync(string idempotencyKey, string resultJson, CancellationToken cancellationToken = default);

    /// <summary>
    /// Marks a step as FAILED so operators can inspect or retry deliberately.
    /// </summary>
    Task FailAsync(string idempotencyKey, string errorCode, CancellationToken cancellationToken = default);
}

public interface IAuditWriter
{
    Task WriteAsync(Guards.AuditEvent auditEvent, CancellationToken cancellationToken = default);
}

public sealed class StepInProgressException : InvalidOperationException
{
    public string IdempotencyKey { get; }

    public StepInProgressException(string idempotencyKey)
        : base($"Step '{idempotencyKey}' is already in progress. Retry later instead of re-executing.")
    {
        IdempotencyKey = idempotencyKey;
    }
}

public sealed class BudgetExceededException : InvalidOperationException
{
    public string Reason { get; }

    public BudgetExceededException(string reason)
        : base($"Agent execution halted by budget guard: {reason}")
    {
        Reason = reason;
    }
}
