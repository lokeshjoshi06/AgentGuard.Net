using AgentGuard.Core.Abstractions;

namespace AgentGuard.Core.Guards;

public sealed record TokenBudgetOptions(
    int MaxToolHops = 6,
    int MaxTokensPerRun = 24_000,
    int MaxConsecutiveToolFailures = 2);

/// <summary>
/// Hard code-level ceilings enforced outside the LLM prompt.
/// Tracks tool hops, cumulative tokens, and consecutive failures on the same tool.
/// </summary>
public sealed class TokenBudgetGuard
{
    private readonly TokenBudgetOptions _options;
    private int _toolHops;
    private int _totalTokens;
    private string? _lastFailedTool;
    private int _consecutiveFailures;

    public TokenBudgetGuard(TokenBudgetOptions? options = null)
    {
        _options = options ?? new TokenBudgetOptions();
    }

    public int ToolHops => _toolHops;
    public int TotalTokens => _totalTokens;

    public void RecordToolHop(string toolName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toolName);
        _toolHops++;

        if (_toolHops > _options.MaxToolHops)
        {
            throw new BudgetExceededException(
                $"Exceeded max tool hops ({_options.MaxToolHops}) while calling '{toolName}'.");
        }
    }

    public void RecordTokenUsage(int inputTokens, int outputTokens)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(inputTokens);
        ArgumentOutOfRangeException.ThrowIfNegative(outputTokens);

        _totalTokens += inputTokens + outputTokens;
        if (_totalTokens > _options.MaxTokensPerRun)
        {
            throw new BudgetExceededException(
                $"Exceeded max tokens per run ({_options.MaxTokensPerRun}). Current total: {_totalTokens}.");
        }
    }

    public void RecordToolFailure(string toolName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(toolName);

        if (string.Equals(_lastFailedTool, toolName, StringComparison.OrdinalIgnoreCase))
        {
            _consecutiveFailures++;
        }
        else
        {
            _lastFailedTool = toolName;
            _consecutiveFailures = 1;
        }

        if (_consecutiveFailures >= _options.MaxConsecutiveToolFailures)
        {
            throw new BudgetExceededException(
                $"Tool '{toolName}' failed {_consecutiveFailures} consecutive times. Aborting loop.");
        }
    }

    public void RecordToolSuccess(string toolName)
    {
        if (string.Equals(_lastFailedTool, toolName, StringComparison.OrdinalIgnoreCase))
        {
            _lastFailedTool = null;
            _consecutiveFailures = 0;
        }
    }
}
