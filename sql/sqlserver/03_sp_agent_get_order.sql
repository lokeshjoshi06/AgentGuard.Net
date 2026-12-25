-- AgentGuard.Net — Least-Privilege Read-Only Stored Procedure Pattern
-- Expose typed stored procedures instead of giving an AI agent raw SQL write access.

CREATE OR ALTER PROCEDURE dbo.sp_Agent_GetOrder
    @OrderId BIGINT
AS
BEGIN
    SET NOCOUNT ON;

    -- Replace dbo.Orders with your actual orders table (protected by RLS on TenantId).
    SELECT TOP (1)
        OrderId,
        Status,
        TotalAmount,
        Currency,
        CreatedAtUtc
    FROM dbo.Orders WITH (READCOMMITTED)
    WHERE OrderId = @OrderId;
END;
GO
