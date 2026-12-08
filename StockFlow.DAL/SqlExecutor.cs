using System.Data;
using Microsoft.Data.SqlClient;
namespace StockFlow.DAL;

public sealed class SqlExecutor(string connectionString)
{
    public async Task<T> QueryAsync<T>(string procedure, Func<SqlDataReader, CancellationToken, Task<T>> read,
        CancellationToken ct, params SqlParameter[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = Create(connection, procedure, parameters);
        await using var reader = await command.ExecuteReaderAsync(ct);
        return await read(reader, ct);
    }

    public async Task ExecuteAsync(string procedure, CancellationToken ct, params SqlParameter[] parameters)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = Create(connection, procedure, parameters);
        await command.ExecuteNonQueryAsync(ct);
    }

    private static SqlCommand Create(SqlConnection connection, string procedure, SqlParameter[] parameters)
    {
        var command = new SqlCommand(procedure, connection) { CommandType = CommandType.StoredProcedure, CommandTimeout = 30 };
        command.Parameters.AddRange(parameters);
        return command;
    }
}

internal static class SqlArgs
{
    public static SqlParameter V(string name, string? value, int size) => new(name, SqlDbType.VarChar, size) { Value = (object?)value ?? DBNull.Value };
    public static SqlParameter N(string name, string? value, int size) => new(name, SqlDbType.NVarChar, size) { Value = (object?)value ?? DBNull.Value };
    public static SqlParameter C(string name, string value, int size) => new(name, SqlDbType.Char, size) { Value = value };
    public static SqlParameter I(string name, int value) => new(name, SqlDbType.Int) { Value = value };
    public static SqlParameter B(string name, bool value) => new(name, SqlDbType.Bit) { Value = value };
    public static SqlParameter D(string name, decimal? value) => new(name, SqlDbType.Decimal) { Precision = 12, Scale = 2, Value = (object?)value ?? DBNull.Value };
    public static SqlParameter T(string name, DateTime? value) => new(name, SqlDbType.DateTime2) { Scale = 3, Value = (object?)value ?? DBNull.Value };
}

internal static class SqlRead
{
    public static string S(SqlDataReader r, string name) => r.GetString(r.GetOrdinal(name));
    public static string? NS(SqlDataReader r, string name) => r.IsDBNull(r.GetOrdinal(name)) ? null : S(r,name);
    public static int I(SqlDataReader r, string name) => r.GetInt32(r.GetOrdinal(name));
    public static bool B(SqlDataReader r, string name) => r.GetBoolean(r.GetOrdinal(name));
    public static decimal? ND(SqlDataReader r, string name) => r.IsDBNull(r.GetOrdinal(name)) ? null : r.GetDecimal(r.GetOrdinal(name));
    public static DateTime T(SqlDataReader r, string name) => DateTime.SpecifyKind(r.GetDateTime(r.GetOrdinal(name)), DateTimeKind.Utc);
    public static DateTime? NT(SqlDataReader r, string name) => r.IsDBNull(r.GetOrdinal(name)) ? null : T(r,name);
    public static async Task<T> One<T>(SqlDataReader r, Func<SqlDataReader,T> map, CancellationToken ct)
        => await r.ReadAsync(ct) ? map(r) : throw new InvalidOperationException("Expected a database result.");
    public static async Task<IReadOnlyList<T>> List<T>(SqlDataReader r, Func<SqlDataReader,T> map, CancellationToken ct)
    {
        var result = new List<T>();
        while (await r.ReadAsync(ct)) result.Add(map(r));
        return result;
    }
    public static async Task Next(SqlDataReader r, CancellationToken ct)
    { if (!await r.NextResultAsync(ct)) throw new InvalidOperationException("Missing result set."); }
}
