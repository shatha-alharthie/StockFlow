using System.Data;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using StockFlow.DAL;
using Xunit;

namespace StockFlow.IntegrationTests;

public sealed class SqlFixture : IAsyncLifetime
{
    private readonly string _name = "StockFlowTest_" + Guid.NewGuid().ToString("N");
    private string? _master;
    private bool _created;
    public string ConnectionString { get; private set; } = null!;
    public string Manager { get; private set; } = null!;
    public SqlExecutor Sql => new(ConnectionString);

    public async Task InitializeAsync()
    {
        var raw = Environment.GetEnvironmentVariable("STOCKFLOW_TEST_SQL");
        var path = Environment.GetEnvironmentVariable("STOCKFLOW_TEST_SCHEMA");
        if (string.IsNullOrWhiteSpace(raw) || string.IsNullOrWhiteSpace(path))
            throw new InvalidOperationException("Set STOCKFLOW_TEST_SQL and STOCKFLOW_TEST_SCHEMA to the local test server and trusted fresh v2 SQL file. Never use production.");
        var script = await File.ReadAllTextAsync(path);
        var prefix = Regex.Match(script, @"(?im)^\s*USE\s+\[?StockFlowDB\]?\s*;\s*\r?\n\s*GO\s*$");
        if (!prefix.Success) throw new InvalidOperationException("Expected the StockFlowDB fresh-install script, not a migration.");
        var body = script[(prefix.Index + prefix.Length)..];
        if (!body.Contains("SessionID", StringComparison.OrdinalIgnoreCase) ||
            !body.Contains("RotatedAt", StringComparison.OrdinalIgnoreCase) ||
            Regex.IsMatch(body, @"(?im)^\s*(USE\s+|(?:CREATE|ALTER|DROP)\s+DATABASE\b|:r\b|:connect\b)"))
            throw new InvalidOperationException("Use the trusted patched fresh-install script without database-switching commands in its schema body.");
        var master = new SqlConnectionStringBuilder(raw) { InitialCatalog = "master", Pooling = false };
        _master = master.ConnectionString;
        master.InitialCatalog = _name;
        ConnectionString = master.ConnectionString;
        try
        {
            await ExecuteAsync(_master, $"CREATE DATABASE [{_name}];");
            _created = true;
            await using var connection = new SqlConnection(ConnectionString);
            await connection.OpenAsync();
            // Keep SET options and all GO batches on the same SQL connection.
            foreach (var batch in Regex.Split(body, @"(?im)^\s*GO\s*(?:--[^\r\n]*)?$"))
            {
                if (string.IsNullOrWhiteSpace(batch)) continue;
                await using var command = new SqlCommand(batch, connection) { CommandTimeout = 120 };
                await command.ExecuteNonQueryAsync();
            }
            await using var bootstrap = new SqlCommand("dbo.SP_BootstrapManager", connection) { CommandType = CommandType.StoredProcedure };
            bootstrap.Parameters.Add("@Name", SqlDbType.NVarChar, 150).Value = "Integration Manager";
            bootstrap.Parameters.Add("@Username", SqlDbType.NVarChar, 100).Value = "integration-manager";
            bootstrap.Parameters.Add("@PasswordHash", SqlDbType.VarChar, 255).Value = "TEST_ONLY_NOT_A_LOGIN_HASH";
            await using var reader = await bootstrap.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) throw new InvalidOperationException("Bootstrap returned no manager.");
            Manager = reader.GetString(reader.GetOrdinal("PublicID"));
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        if (!_created || _master is null) return;
        await ExecuteAsync(_master, $"IF DB_ID(N'{_name}') IS NOT NULL BEGIN ALTER DATABASE [{_name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{_name}]; END;");
        _created = false;
    }

    private static async Task ExecuteAsync(string connectionString, string text)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(text, connection) { CommandTimeout = 120 };
        await command.ExecuteNonQueryAsync();
    }
}
