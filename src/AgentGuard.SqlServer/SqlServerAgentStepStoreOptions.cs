using System.Text.RegularExpressions;

namespace AgentGuard.SqlServer;

/// <summary>
/// Configuration options for <see cref="SqlServerAgentStepStore"/>.
/// </summary>
public sealed partial class SqlServerAgentStepStoreOptions
{
    public string ConnectionString { get; set; } = string.Empty;

    public string SchemaName { get; set; } = "dbo";

    public string TableName { get; set; } = "AgentSteps";

    public string DefaultTenantId { get; set; } = "default";

    public string DefaultToolName { get; set; } = "agent_step";

    /// <summary>
    /// If a step remains in <see cref="AgentGuard.Core.Abstractions.StepStatus.InProgress"/>
    /// longer than this duration, another worker may atomically reclaim it.
    /// Set to <see cref="TimeSpan.Zero"/> to disable stale lease reclamation.
    /// </summary>
    public TimeSpan StaleLeaseTimeout { get; set; } = TimeSpan.FromMinutes(5);

    [GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
    private static partial Regex SafeSqlIdentifierRegex();

    internal void Validate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
        {
            throw new ArgumentException("ConnectionString must be provided.", nameof(ConnectionString));
        }

        if (!SafeSqlIdentifierRegex().IsMatch(SchemaName))
        {
            throw new ArgumentException($"Invalid SQL schema identifier: '{SchemaName}'.", nameof(SchemaName));
        }

        if (!SafeSqlIdentifierRegex().IsMatch(TableName))
        {
            throw new ArgumentException($"Invalid SQL table identifier: '{TableName}'.", nameof(TableName));
        }

        if (string.IsNullOrWhiteSpace(DefaultTenantId) || DefaultTenantId.Length > 64)
        {
            throw new ArgumentException("DefaultTenantId must be 1..64 characters.", nameof(DefaultTenantId));
        }

        if (string.IsNullOrWhiteSpace(DefaultToolName) || DefaultToolName.Length > 100)
        {
            throw new ArgumentException("DefaultToolName must be 1..100 characters.", nameof(DefaultToolName));
        }

        if (StaleLeaseTimeout < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(StaleLeaseTimeout), "StaleLeaseTimeout cannot be negative.");
        }
    }

    internal string QualifiedTableName => $"[{SchemaName}].[{TableName}]";
}
