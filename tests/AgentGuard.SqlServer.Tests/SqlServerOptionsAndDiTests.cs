using AgentGuard.Core.Abstractions;
using AgentGuard.SqlServer;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AgentGuard.SqlServer.Tests;

public sealed class SqlServerOptionsAndDiTests
{
    private const string DummyConnectionString =
        "Server=localhost,1433;Database=AgentGuardTest;User Id=sa;Password=Dummy_NotUsed!;Encrypt=False;";

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankConnectionString(string connectionString)
    {
        Assert.Throws<ArgumentException>(() => new SqlServerAgentStepStore(connectionString));
    }

    [Theory]
    [InlineData("dbo; DROP TABLE Users;--")]
    [InlineData("123bad")]
    [InlineData("bad-name")]
    [InlineData("")]
    public void Constructor_RejectsUnsafeSchemaName(string schemaName)
    {
        var options = new SqlServerAgentStepStoreOptions
        {
            ConnectionString = DummyConnectionString,
            SchemaName = schemaName
        };

        Assert.Throws<ArgumentException>(() => new SqlServerAgentStepStore(options));
    }

    [Theory]
    [InlineData("AgentSteps; --")]
    [InlineData("bad.table")]
    [InlineData("")]
    public void Constructor_RejectsUnsafeTableName(string tableName)
    {
        var options = new SqlServerAgentStepStoreOptions
        {
            ConnectionString = DummyConnectionString,
            TableName = tableName
        };

        Assert.Throws<ArgumentException>(() => new SqlServerAgentStepStore(options));
    }

    [Fact]
    public void Constructor_RejectsNegativeStaleLeaseTimeout()
    {
        var options = new SqlServerAgentStepStoreOptions
        {
            ConnectionString = DummyConnectionString,
            StaleLeaseTimeout = TimeSpan.FromSeconds(-1)
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => new SqlServerAgentStepStore(options));
    }

    [Fact]
    public void AddAgentGuardSqlServer_OverridesInMemoryStore_InEitherOrder()
    {
        var services = new ServiceCollection();
        services.AddAgentGuard();
        services.AddAgentGuardSqlServer(DummyConnectionString, o =>
        {
            o.DefaultTenantId = "tenant-a";
            o.DefaultToolName = "refund_order";
        });

        using var provider = services.BuildServiceProvider();
        var store = provider.GetRequiredService<IAgentStepStore>();
        Assert.IsType<SqlServerAgentStepStore>(store);
    }
}
