# AgentGuard.Net

Practical **.NET 10 LTS guardrails for production AI agents**.

Built for backend and cloud engineers who don't trust a system prompt to protect production data, budgets, or retries.

## What's Inside (`v0.3`)

| Component | File | What it prevents |
| --- | --- | --- |
| **IdempotencyGuard** | `src/AgentGuard.Core/Guards/IdempotencyGuard.cs` | Duplicate writes/refunds after client timeouts using deterministic keys + two-phase `IN_PROGRESS → COMPLETED` state |
| **SqlServerAgentStepStore** | `src/AgentGuard.SqlServer/SqlServerAgentStepStore.cs` | Race-condition double execution in production SQL Server / Azure SQL via atomic `UNIQUE` constraint insert, explicit `SqlDbType` parameters, and stale-lease recovery |
| **RetryPolicy** | `src/AgentGuard.Core/Guards/RetryPolicy.cs` | Thundering-herd retry storms via exponential backoff + full jitter and strict status-code classification |
| **TokenBudgetGuard** | `src/AgentGuard.Core/Guards/TokenBudgetGuard.cs` | Infinite tool-call loops, runaway context token spend, and repeated stuck tool calls |
| **AuditEvent** | `src/AgentGuard.Core/Guards/AuditEvent.cs` | Untraceable agent actions — hashes raw arguments with SHA-256 via `AuditEvent.Create(...)` so PII/secrets never hit audit logs |
| **DI Extensions** | `src/AgentGuard.Core/DependencyInjection/ServiceCollectionExtensions.cs` + `src/AgentGuard.SqlServer/SqlServerServiceCollectionExtensions.cs` | One-line `services.AddAgentGuard(...)` and `services.AddAgentGuardSqlServer(...)` |
| **SQL Server Pack** | `sql/sqlserver/*.sql` | `UNIQUE` step lock table, append-only audit table, Row-Level Security (`SESSION_CONTEXT`), and read-only stored procedure pattern |
| **Cloud CI (with real SQL Server)** | `.github/workflows/ci.yml` | Compiles on **.NET 10 LTS**, starts a **SQL Server 2022 service container**, applies `01_schema.sql`, and runs both unit and real SQL integration tests |

## Quick Example: Register With SQL Server (`.NET 10`)

```csharp
builder.Services.AddAgentGuardSqlServer(
    builder.Configuration.GetConnectionString("AgentGuard")!,
    sql =>
    {
        sql.DefaultTenantId = "acme";
        sql.DefaultToolName = "refund_order";
        sql.StaleLeaseTimeout = TimeSpan.FromMinutes(5);
    });

builder.Services.AddAgentGuard(options =>
{
    options.MaxToolHops = 6;
    options.MaxTokensPerRun = 24_000;
    options.MaxRetries = 3;
});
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

This repo includes `.github/workflows/ci.yml`. Push or upload to GitHub and the **Actions** tab will compile, spin up SQL Server 2022, apply `sql/sqlserver/01_schema.sql`, and run all xUnit unit + concurrency integration tests automatically.

## Roadmap

- [x] `v0.1`: Core guards (`Idempotency`, `RetryPolicy`, `TokenBudgetGuard`, `AuditEvent`), SQL Server safety scripts, xUnit suite, GitHub Actions CI
- [x] `v0.2`: Upgraded to `.NET 10 LTS`, `services.AddAgentGuard(...)` DI extensions with scoped per-run budgets, `AuditEvent.Create(...)` helper + unit tests
- [x] `v0.3`: `AgentGuard.SqlServer` (`SqlServerAgentStepStore`, `Microsoft.Data.SqlClient 8.0.0`, atomic `UNIQUE`-constraint claim, stale-lease recovery) + real SQL Server 2022 integration tests in CI
- [ ] `v0.4`: `Microsoft.Extensions.Http.Resilience` adapter + OpenTelemetry `ActivitySource` tracing

## Author

Built by **Lokesh Joshi** — follow on X: [@LokeshJoshi_06](https://x.com/LokeshJoshi_06)

## License

MIT — free to use, modify, and learn from.
