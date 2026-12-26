# AgentGuard.Net

Practical **.NET 10 LTS guardrails for production AI agents**.

Built for backend and cloud engineers who don't trust a system prompt to protect production data, budgets, or retries.

## What's Inside (`v0.2`)

| Component | File | What it prevents |
| --- | --- | --- |
| **IdempotencyGuard** | `src/AgentGuard.Core/Guards/IdempotencyGuard.cs` | Duplicate writes/refunds after client timeouts using deterministic keys + two-phase `IN_PROGRESS → COMPLETED` state |
| **RetryPolicy** | `src/AgentGuard.Core/Guards/RetryPolicy.cs` | Thundering-herd retry storms via exponential backoff + full jitter and strict status-code classification |
| **TokenBudgetGuard** | `src/AgentGuard.Core/Guards/TokenBudgetGuard.cs` | Infinite tool-call loops, runaway context token spend, and repeated stuck tool calls |
| **AuditEvent** | `src/AgentGuard.Core/Guards/AuditEvent.cs` | Untraceable agent actions — hashes raw arguments with SHA-256 via `AuditEvent.Create(...)` so PII/secrets never hit audit logs |
| **DI Extensions** | `src/AgentGuard.Core/DependencyInjection/ServiceCollectionExtensions.cs` | One-line `services.AddAgentGuard(...)` with safe lifetimes (`IdempotencyGuard`/`RetryPolicy` Singleton, `TokenBudgetGuard` Scoped per run, `TryAddSingleton` store override) |
| **SQL Server Pack** | `sql/sqlserver/*.sql` | `UNIQUE` step lock table, append-only audit table, Row-Level Security (`SESSION_CONTEXT`), and read-only stored procedure pattern |
| **Cloud CI** | `.github/workflows/ci.yml` | Runs `dotnet build` and `dotnet test` automatically on **.NET 10 LTS** via GitHub Actions (free on public repos) |

## Quick Example: Register With DI (`.NET 10`)

```csharp
builder.Services.AddAgentGuard(options =>
{
    options.MaxToolHops = 6;
    options.MaxTokensPerRun = 24_000;
    options.MaxRetries = 3;
});
```

To plug in your production SQL Server step store, register `IAgentStepStore` before calling `AddAgentGuard()` — `TryAddSingleton` keeps your override intact:

```csharp
builder.Services.AddSingleton<IAgentStepStore, SqlServerAgentStepStore>();
builder.Services.AddAgentGuard();
```

## Quick Example: Two-Phase Idempotency Guard

```csharp
var result = await guard.ExecuteAsync(
    runId: "run-101",
    stepId: "step-3",
    toolName: "refund_order",
    payloadJson: "{\"orderId\":4821,\"amount\":1200}",
    action: async (idempotencyKey, ct) =>
    {
        return await CallRefundApiAsync(idempotencyKey, ct);
    });
```

## Run Without Installing Anything Locally

This repo includes `.github/workflows/ci.yml`. Push or upload to GitHub and the **Actions** tab will compile and run all xUnit tests on **.NET 10 LTS** in the cloud automatically.

## Roadmap

- [x] `v0.1`: Core guards (`Idempotency`, `RetryPolicy`, `TokenBudgetGuard`, `AuditEvent`), SQL Server safety scripts, xUnit suite, GitHub Actions CI
- [x] `v0.2`: Upgraded to `.NET 10 LTS`, `services.AddAgentGuard(...)` DI extensions with scoped per-run budgets, `AuditEvent.Create(...)` helper + unit tests
- [ ] `v0.3`: SQL Server `IAgentStepStore` implementation (`Microsoft.Data.SqlClient`)
- [ ] `v0.4`: `Microsoft.Extensions.Http.Resilience` adapter + OpenTelemetry `ActivitySource` tracing

## Author

Built by **Lokesh Joshi** — follow on X: [@LokeshJoshi_06](https://x.com/LokeshJoshi_06)

## License

MIT — free to use, modify, and learn from.
