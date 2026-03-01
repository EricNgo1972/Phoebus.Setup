namespace Phoebus.Setup.Models;

public class DatabaseConfig
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 1433;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string DatabaseName { get; set; } = string.Empty;

    public string BuildConnectionString(string? databaseOverride = null)
    {
        var builder = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder
        {
            DataSource = $"{Host},{Port}",
            UserID = Username,
            Password = Password,
            InitialCatalog = string.IsNullOrWhiteSpace(databaseOverride) ? DatabaseName : databaseOverride,
            Encrypt = false,
            TrustServerCertificate = true,
            ConnectTimeout = 60
        };

        return builder.ConnectionString;
    }
}
