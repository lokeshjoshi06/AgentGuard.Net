using AgentGuard.Core.Abstractions;
using AgentGuard.SqlServer;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Dependency injection registration helpers for AgentGuard.SqlServer.
/// </summary>
public static class AgentGuardSqlServerServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="SqlServerAgentStepStore"/> as the singleton <see cref="IAgentStepStore"/>.
    /// Call before <c>AddAgentGuard()</c> so the SQL Server store overrides the in-memory default.
    /// </summary>
    public static IServiceCollection AddAgentGuardSqlServer(
        this IServiceCollection services,
        string connectionString,
        Action<SqlServerAgentStepStoreOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new SqlServerAgentStepStoreOptions { ConnectionString = connectionString };
        configure?.Invoke(options);

        // Validate eagerly at startup rather than failing on the first agent step.
        var store = new SqlServerAgentStepStore(options);
        services.RemoveAll<IAgentStepStore>();
        services.AddSingleton<IAgentStepStore>(store);

        return services;
    }
}
