using AgentGuard.Core.Abstractions;
using AgentGuard.Core.Guards;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AgentGuard.Core.Tests;

public class ServiceCollectionExtensionsTests
{
    private sealed class CustomStepStore : IAgentStepStore
    {
        public Task<StepClaimResult> TryClaimAsync(string idempotencyKey, CancellationToken cancellationToken = default)
            => Task.FromResult(new StepClaimResult(true, StepStatus.InProgress));

        public Task CompleteAsync(string idempotencyKey, string resultJson, CancellationToken cancellationToken = default)
            => Task.CompletedTask;

        public Task FailAsync(string idempotencyKey, string errorCode, CancellationToken cancellationToken = default)
            => Task.CompletedTask;
    }

    [Fact]
    public void AddAgentGuard_RegistersDefaultsAndAppliesOptions()
    {
        var services = new ServiceCollection();
        services.AddAgentGuard(options =>
        {
            options.MaxToolHops = 3;
            options.MaxTokensPerRun = 5_000;
            options.MaxRetries = 5;
        });

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var store = scope.ServiceProvider.GetRequiredService<IAgentStepStore>();
        var idempotency = scope.ServiceProvider.GetRequiredService<IdempotencyGuard>();
        var retryPolicy = scope.ServiceProvider.GetRequiredService<RetryPolicy>();
        var budgetOptions = scope.ServiceProvider.GetRequiredService<TokenBudgetOptions>();
        var budgetGuard = scope.ServiceProvider.GetRequiredService<TokenBudgetGuard>();

        Assert.NotNull(store);
        Assert.NotNull(idempotency);
        Assert.NotNull(budgetGuard);
        Assert.Equal(5, retryPolicy.MaxRetries);
        Assert.Equal(3, budgetOptions.MaxToolHops);
        Assert.Equal(5_000, budgetOptions.MaxTokensPerRun);
    }

    [Fact]
    public void AddAgentGuard_RegistersTokenBudgetGuardAsScoped()
    {
        var services = new ServiceCollection();
        services.AddAgentGuard();

        using var provider = services.BuildServiceProvider();
        using var scope1 = provider.CreateScope();
        using var scope2 = provider.CreateScope();

        var guard1 = scope1.ServiceProvider.GetRequiredService<TokenBudgetGuard>();
        var guard2 = scope2.ServiceProvider.GetRequiredService<TokenBudgetGuard>();

        guard1.RecordToolHop("search");

        Assert.NotSame(guard1, guard2);
        Assert.Equal(1, guard1.ToolHops);
        Assert.Equal(0, guard2.ToolHops);
    }

    [Fact]
    public void AddAgentGuard_DoesNotOverrideCustomStepStore()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IAgentStepStore, CustomStepStore>();
        services.AddAgentGuard();

        using var provider = services.BuildServiceProvider();
        var store = provider.GetRequiredService<IAgentStepStore>();

        Assert.IsType<CustomStepStore>(store);
    }
}
