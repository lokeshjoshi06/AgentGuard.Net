-- AgentGuard.Net — SQL Server Schema (Least-Privilege Ready)
-- Enforces two-phase idempotency via UNIQUE constraint (no check-then-insert race).

CREATE TABLE dbo.AgentSteps
(
    StepId           BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    IdempotencyKey   NVARCHAR(200)        NOT NULL,
    TenantId         NVARCHAR(64)         NOT NULL,
    ToolName         NVARCHAR(100)        NOT NULL,
    Status           TINYINT              NOT NULL, -- 1=InProgress, 2=Completed, 3=Failed
    ResultJson       NVARCHAR(MAX)        NULL,
    CreatedAtUtc     DATETIME2(3)         NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc     DATETIME2(3)         NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT UQ_AgentSteps_IdempotencyKey UNIQUE (IdempotencyKey)
);
GO

-- Append-only audit table: grant INSERT only to the agent SQL login (never UPDATE/DELETE).
CREATE TABLE dbo.AgentAuditLogs
(
    AuditId          BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    TimestampUtc     DATETIME2(3)         NOT NULL DEFAULT SYSUTCDATETIME(),
    TraceId          NVARCHAR(64)         NOT NULL,
    TenantId         NVARCHAR(64)         NOT NULL,
    UserId           NVARCHAR(128)        NOT NULL,
    AgentId          NVARCHAR(100)        NOT NULL,
    ToolName         NVARCHAR(100)        NOT NULL,
    ArgumentsSha256  CHAR(64)             NOT NULL,
    Decision         NVARCHAR(16)         NOT NULL, -- ALLOW / DENY
    Outcome          NVARCHAR(32)         NOT NULL,
    TotalTokens      INT                  NOT NULL,
    LatencyMs        BIGINT               NOT NULL,
    IdempotencyKey   NVARCHAR(200)        NULL
);
GO
