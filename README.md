# AgentGuard.Net

Practical, zero-dependency **.NET 8 guardrails for production AI agents**.

Built for backend and cloud engineers who don't trust a system prompt to protect production data, budgets, or retries.

## What's Inside (`v0.1`)

| Component | File | What it prevents |
| --- | --- | --- |
| **IdempotencyGuard** | `src/AgentGuard.Core/Guards/IdempotencyGuard.cs` | Duplicate writes/refunds after client timeouts using deterministic keys + two-phase `IN_PROGRESS → COMPLETED` state |
| **RetryPolicy** | `src/AgentGuard.Core/Guards/RetryPolicy.cs` | Thundering-herd retry storms via exponential backoff + full jitter and strict status-code classification |
| **TokenBudgetGuard** | `src/AgentGuard.Core/Guards/TokenBudgetGuard.cs` | Infinite tool-call loops, runaway context token spend, and repeated stuck tool calls |
| **AuditEvent** | `src/AgentGuard.Core/Guards/AuditEvent.cs` | Untraceable agent actions — logs `TraceId`, `UserId`, `TenantId`, tool name, args hash, tokens, latency, and allow/deny outcome |
| **SQL Server Pack** | `sql/sqlserver/*.sql` | `UNIQUE` step lock table, append-only audit table, Row-Level Security (`SESSION_CONTEXT`), and read-only stored procedure pattern |
| **Cloud CI** | `.github/workflows/ci.yml` | Runs `dotnet build` and `dotnet test` automatically on GitHub Actions (free on public repos) |

## Quick Example: Two-Phase Idempotency Guard

```csharp
var store = new InMemoryAgentStepStore();
var guard = new IdempotencyGuard(store);

var result = await guard.ExecuteAsync(
    runId: "run-101",
    stepId: "step-3",
    toolName: "refund_order",
    payloadJson: "{\"orderId\":4821,\"amount\":1200}",
    action: async (idempotencyKey, ct) =>
    {
        // Forward idempotencyKey in your HTTP header:
        // req.Headers.Add("Idempotency-Key", idempotencyKey);
        return await CallRefundApiAsync(idempotencyKey, ct);
    });
```

## Run Without Installing Anything Locally

This repo includes `.github/workflows/ci.yml`. Push or upload to GitHub and the **Actions** tab will compile and run all xUnit tests in the cloud automatically.

## Roadmap

- [x] `v0.1`: Core guards (`Idempotency`, `RetryPolicy`, `TokenBudgetGuard`, `AuditEvent`), SQL Server safety scripts, xUnit suite, GitHub Actions CI
- [ ] `v0.2`: SQL Server `IAgentStepStore` implementation (`Microsoft.Data.SqlClient`)
- [ ] `v0.3`: `Microsoft.Extensions.Http.Resilience` adapter + OpenTelemetry `ActivitySource` tracing
- [ ] `v0.4`: CI prompt-injection & cross-tenant eval test templates

## Author

Built by **Lokesh Joshi** — follow on X: [@LokeshJoshi_06](https://x.com/LokeshJoshi_06)

## License

MIT — free to use, modify, and learn from.
