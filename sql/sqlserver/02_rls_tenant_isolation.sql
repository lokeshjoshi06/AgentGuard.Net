-- AgentGuard.Net — SQL Server Row-Level Security (Tenant Isolation)
-- Ensures an agent acting for Tenant A can never read or write Tenant B rows.

CREATE SCHEMA Security;
GO

CREATE FUNCTION Security.fn_TenantAccessPredicate(@TenantId NVARCHAR(64))
RETURNS TABLE
WITH SCHEMABINDING
AS
RETURN SELECT 1 AS fn_Result
WHERE @TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS NVARCHAR(64));
GO

CREATE SECURITY POLICY Security.AgentStepsTenantPolicy
ADD FILTER PREDICATE Security.fn_TenantAccessPredicate(TenantId) ON dbo.AgentSteps,
ADD BLOCK PREDICATE Security.fn_TenantAccessPredicate(TenantId) ON dbo.AgentSteps AFTER INSERT,
ADD BLOCK PREDICATE Security.fn_TenantAccessPredicate(TenantId) ON dbo.AgentSteps AFTER UPDATE
WITH (STATE = ON);
GO
