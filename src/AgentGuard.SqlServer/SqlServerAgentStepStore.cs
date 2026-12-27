using System.Data;
using AgentGuard.Core.Abstractions;
using Microsoft.Data.SqlClient;

namespace AgentGuard.SqlServer;

/// <summary>
/// Production SQL Server / Azure SQL implementation of <see cref="IAgentStepStore"/>.
/// Uses an atomic INSERT backed by UQ_AgentSteps_IdempotencyKey (never check-then-insert),
/// explicit SqlDbType parameters (no implicit type casts), and optional stale-lease recovery.
/// </summary>
public sealed class SqlServerAgentStepStore : IAgentStepStore
{
    private const int SqlErrorPrimaryKeyViolation = 2627;
    private const int SqlErrorUniqueIndexViolation = 2601;

    private readonly SqlServerAgentStepStoreOptions _options;
    private readonly string _insertSql;
    private readonly string _selectSql;
    private readonly string _reclaimSql;
    private readonly string _completeSql;
    private readonly string _failSql;

    public SqlServerAgentStepStore(string connectionString)
        : this(new SqlServerAgentStepStoreOptions { ConnectionString = connectionString })
    {
    }

    public SqlServerAgentStepStore(SqlServerAgentStepStoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.Validate();

        _options = options;
        var table = options.QualifiedTableName;

        _insertSql = $"""
            INSERT INTO {table} (IdempotencyKey, TenantId, ToolName, Status, CreatedAtUtc, UpdatedAtUtc)
            VALUES (@key, @tenantId, @toolName, @status, SYSUTCDATETIME(), SYSUTCDATETIME());
            """;

        _selectSql = $"""
            SELECT Status, ResultJson, UpdatedAtUtc
            FROM {table}
            WHERE IdempotencyKey = @key;
            """;

        _reclaimSql = $"""
            UPDATE {table}
            SET UpdatedAtUtc = SYSUTCDATETIME()
            WHERE IdempotencyKey = @key
              AND Status = @inProgressStatus
              AND UpdatedAtUtc = @expectedUpdatedAtUtc;
            """;

        _completeSql = $"""
            UPDATE {table}
            SET Status = @status,
                ResultJson = @resultJson,
                UpdatedAtUtc = SYSUTCDATETIME()
            WHERE IdempotencyKey = @key;
            """;

        _failSql = $"""
            UPDATE {table}
            SET Status = @status,
                ResultJson = @errorCode,
                UpdatedAtUtc = SYSUTCDATETIME()
            WHERE IdempotencyKey = @key;
            """;
    }

    public async Task<StepClaimResult> TryClaimAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        if (idempotencyKey.Length > 200)
        {
            throw new ArgumentException("IdempotencyKey cannot exceed 200 characters.", nameof(idempotencyKey));
        }

        await using var conn = new SqlConnection(_options.ConnectionString);
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

        try
        {
            await using var insertCmd = new SqlCommand(_insertSql, conn);
            AddKeyParameter(insertCmd, idempotencyKey);
            insertCmd.Parameters.Add("@tenantId", SqlDbType.NVarChar, 64).Value = _options.DefaultTenantId;
            insertCmd.Parameters.Add("@toolName", SqlDbType.NVarChar, 100).Value = _options.DefaultToolName;
            insertCmd.Parameters.Add("@status", SqlDbType.TinyInt).Value = (byte)StepStatus.InProgress;

            await insertCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            return new StepClaimResult(Claimed: true, Status: StepStatus.InProgress);
        }
        catch (SqlException ex) when (ex.Number is SqlErrorPrimaryKeyViolation or SqlErrorUniqueIndexViolation)
        {
            // Another worker already inserted this key; read its authoritative state.
        }

        StepStatus existingStatus;
        string? existingResult;
        DateTime existingUpdatedAtUtc;

        await using (var selectCmd = new SqlCommand(_selectSql, conn))
        {
            AddKeyParameter(selectCmd, idempotencyKey);
            await using var reader = await selectCmd.ExecuteReaderAsync(
                CommandBehavior.SingleRow,
                cancellationToken).ConfigureAwait(false);

            if (!await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                // Row vanished concurrently; caller can safely retry.
                return new StepClaimResult(Claimed: false, Status: StepStatus.InProgress);
            }

            existingStatus = (StepStatus)reader.GetByte(0);
            existingResult = reader.IsDBNull(1) ? null : reader.GetString(1);
            existingUpdatedAtUtc = DateTime.SpecifyKind(reader.GetDateTime(2), DateTimeKind.Utc);
        }

        if (existingStatus == StepStatus.InProgress &&
            _options.StaleLeaseTimeout > TimeSpan.Zero &&
            (DateTime.UtcNow - existingUpdatedAtUtc) >= _options.StaleLeaseTimeout)
        {
            await using var reclaimCmd = new SqlCommand(_reclaimSql, conn);
            AddKeyParameter(reclaimCmd, idempotencyKey);
            reclaimCmd.Parameters.Add("@inProgressStatus", SqlDbType.TinyInt).Value = (byte)StepStatus.InProgress;
            var expectedParam = reclaimCmd.Parameters.Add("@expectedUpdatedAtUtc", SqlDbType.DateTime2);
            expectedParam.Scale = 3;
            expectedParam.Value = existingUpdatedAtUtc;

            var reclaimed = await reclaimCmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            if (reclaimed == 1)
            {
                return new StepClaimResult(Claimed: true, Status: StepStatus.InProgress);
            }
        }

        return new StepClaimResult(
            Claimed: false,
            Status: existingStatus,
            SavedResultJson: existingResult);
    }

    public async Task CompleteAsync(
        string idempotencyKey,
        string resultJson,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        ArgumentNullException.ThrowIfNull(resultJson);

        await using var conn = new SqlConnection(_options.ConnectionString);
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var cmd = new SqlCommand(_completeSql, conn);
        AddKeyParameter(cmd, idempotencyKey);
        cmd.Parameters.Add("@status", SqlDbType.TinyInt).Value = (byte)StepStatus.Completed;
        cmd.Parameters.Add("@resultJson", SqlDbType.NVarChar, -1).Value = resultJson;

        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    public async Task FailAsync(
        string idempotencyKey,
        string errorCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        ArgumentNullException.ThrowIfNull(errorCode);

        await using var conn = new SqlConnection(_options.ConnectionString);
        await conn.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var cmd = new SqlCommand(_failSql, conn);
        AddKeyParameter(cmd, idempotencyKey);
        cmd.Parameters.Add("@status", SqlDbType.TinyInt).Value = (byte)StepStatus.Failed;
        cmd.Parameters.Add("@errorCode", SqlDbType.NVarChar, -1).Value = errorCode;

        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
    }

    private static void AddKeyParameter(SqlCommand cmd, string idempotencyKey)
    {
        cmd.Parameters.Add("@key", SqlDbType.NVarChar, 200).Value = idempotencyKey;
    }
}
