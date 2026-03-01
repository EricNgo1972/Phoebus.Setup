using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Phoebus.Setup.Models;

namespace Phoebus.Setup.Services;

public interface ISqlValidationService
{
    Task<SqlTestResult> TestConnectionAsync(DatabaseConfig config, CancellationToken cancellationToken = default);
    Task<SqlCreateDatabaseResult> CreateDatabaseAsync(DatabaseConfig config, CancellationToken cancellationToken = default);
}

public sealed record SqlTestResult(
    bool Success,
    string Message,
    string? ServerVersion = null,
    bool? DatabaseExists = null);

public sealed record SqlCreateDatabaseResult(bool Success, string Message);

public class SqlValidationService(ILogger<SqlValidationService> logger) : ISqlValidationService
{
    private readonly ILogger<SqlValidationService> _logger = logger;

    public async Task<SqlTestResult> TestConnectionAsync(
        DatabaseConfig config,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var conn = new SqlConnection(config.BuildConnectionString());
            await conn.OpenAsync(cancellationToken);

            await using var checkCmd = new SqlCommand("SELECT DB_ID(@db)", conn);
            checkCmd.Parameters.AddWithValue("@db", config.DatabaseName);
            var existsObj = await checkCmd.ExecuteScalarAsync(cancellationToken);
            var exists = existsObj != DBNull.Value && existsObj is not null;

            var status = exists
                ? "Connection successful. Database exists."
                : "Connection successful. Database does not exist.";

            return new SqlTestResult(true, status, conn.ServerVersion, exists);
        }
        catch (SqlException ex)
        {
            _logger.LogWarning(ex, "SQL connection failed");
            return new SqlTestResult(false, $"Connection failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected SQL validation error");
            return new SqlTestResult(false, "Unexpected error while testing SQL connection.");
        }
    }

    public async Task<SqlCreateDatabaseResult> CreateDatabaseAsync(
        DatabaseConfig config,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var conn = new SqlConnection(config.BuildConnectionString("master"));
            await conn.OpenAsync(cancellationToken);

            var escapedDatabaseName = config.DatabaseName.Replace("]", "]]", StringComparison.Ordinal);
            var sql = $"IF DB_ID(@dbName) IS NULL CREATE DATABASE [{escapedDatabaseName}]";

            await using var cmd = new SqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@dbName", config.DatabaseName);
            await cmd.ExecuteNonQueryAsync(cancellationToken);

            return new SqlCreateDatabaseResult(true, "Database is ready.");
        }
        catch (SqlException ex)
        {
            _logger.LogWarning(ex, "Database creation failed");
            return new SqlCreateDatabaseResult(false, $"Create database failed: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected SQL database creation error");
            return new SqlCreateDatabaseResult(false, "Unexpected error while creating database.");
        }
    }
}
