using System.Collections.Concurrent;
using AgentGuard.Core.Abstractions;

namespace AgentGuard.Core.Stores;

/// <summary>
/// Thread-safe in-memory reference implementation of IAgentStepStore.
/// Ideal for unit tests, CI pipelines, and local prototyping without SQL Server.
/// </summary>
public sealed class InMemoryAgentStepStore : IAgentStepStore
{
    private sealed class Entry
    {
        public StepStatus Status { get; set; }
        public string? ResultJson { get; set; }
    }

    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly object _lock = new();

    public Task<StepClaimResult> TryClaimAsync(string idempotencyKey, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);

        lock (_lock)
        {
            if (_entries.TryGetValue(idempotencyKey, out var existing))
            {
                return Task.FromResult(new StepClaimResult(
                    Claimed: false,
                    Status: existing.Status,
                    SavedResultJson: existing.ResultJson));
            }

            _entries[idempotencyKey] = new Entry { Status = StepStatus.InProgress };
            return Task.FromResult(new StepClaimResult(Claimed: true, Status: StepStatus.InProgress));
        }
    }

    public Task CompleteAsync(string idempotencyKey, string resultJson, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _entries[idempotencyKey] = new Entry
            {
                Status = StepStatus.Completed,
                ResultJson = resultJson
            };
        }

        return Task.CompletedTask;
    }

    public Task FailAsync(string idempotencyKey, string errorCode, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            _entries[idempotencyKey] = new Entry
            {
                Status = StepStatus.Failed,
                ResultJson = errorCode
            };
        }

        return Task.CompletedTask;
    }
}
