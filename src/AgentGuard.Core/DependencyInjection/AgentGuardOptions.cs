using AgentGuard.Core.Guards;

namespace AgentGuard.Core.DependencyInjection;

/// <summary>
/// Configuration options for registering AgentGuard services via dependency injection.
/// </summary>
public sealed class AgentGuardOptions
{
    public int MaxToolHops { get; set; } = 6;
    public int MaxTokensPerRun { get; set; } = 24_000;
    public int MaxConsecutiveToolFailures { get; set; } = 2;
    public int MaxRetries { get; set; } = 3;
    public TimeSpan BaseRetryDelay { get; set; } = TimeSpan.FromMilliseconds(500);
    public TimeSpan MaxRetryDelay { get; set; } = TimeSpan.FromSeconds(8);

    public TokenBudgetOptions ToTokenBudgetOptions() =>
        new(
            MaxToolHops: MaxToolHops,
            MaxTokensPerRun: MaxTokensPerRun,
            MaxConsecutiveToolFailures: MaxConsecutiveToolFailures);
}
