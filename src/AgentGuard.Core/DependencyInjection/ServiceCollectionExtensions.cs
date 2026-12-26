using AgentGuard.Core.Abstractions;
using AgentGuard.Core.DependencyInjection;
using AgentGuard.Core.Guards;
using AgentGuard.Core.Stores;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Dependency injection registration helpers for AgentGuard.Core.
/// </summary>
public static class AgentGuardServiceCollectionExtensions
{
    /// <summary>
    /// Registers AgentGuard services with safe default lifetimes:
    /// <see cref="IAgentStepStore"/>, <see cref="IdempotencyGuard"/>, and <see cref="RetryPolicy"/> as singletons;
    /// <see cref="TokenBudgetGuard"/> as scoped so each agent run tracks its own hop and token ceiling.
    /// Pre-register a custom <see cref="IAgentStepStore"/> (for example SQL Server) before calling this method to override the in-memory default.
    /// </summary>
    public static IServiceCollection AddAgentGuard(
        this IServiceCollection services,
        Action<AgentGuardOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new AgentGuardOptions();
        configure?.Invoke(options);

        services.TryAddSingleton<IAgentStepStore, InMemoryAgentStepStore>();
        services.TryAddSingleton(options.ToTokenBudgetOptions());
        services.TryAddSingleton<IdempotencyGuard>();
        services.TryAddSingleton<RetryPolicy>(_ => new RetryPolicy(
            maxRetries: options.MaxRetries,
            baseDelay: options.BaseRetryDelay,
            maxDelay: options.MaxRetryDelay));
        services.TryAddScoped<TokenBudgetGuard>();

        return services;
    }
}
