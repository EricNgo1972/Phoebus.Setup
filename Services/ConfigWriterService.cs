using System.Text.Json;
using Microsoft.Extensions.Logging;
using Phoebus.Setup.Models;

namespace Phoebus.Setup.Services;

public interface IConfigWriterService
{
    Task<ConfigWriteResult> WriteAsync(SetupState setupState, CancellationToken cancellationToken = default);
}

public sealed record ConfigWriteResult(bool Success, string Message);

public class ConfigWriterService(ILogger<ConfigWriterService> logger) : IConfigWriterService
{
    private readonly ILogger<ConfigWriterService> _logger = logger;
    private const string ConfigDirectory = "/etc/phoebus";
    private const string ConfigPath = "/etc/phoebus/config.json";

    public async Task<ConfigWriteResult> WriteAsync(SetupState setupState, CancellationToken cancellationToken = default)
    {
        try
        {
            Directory.CreateDirectory(ConfigDirectory);

            var existing = await ReadConfigAsync(cancellationToken);
            existing.Configured = true;
            existing.Database.ConnectionString = setupState.DatabaseConnectionString;
            existing.Company.CompanyName = setupState.CompanyName;
            existing.Company.Email = setupState.Email;
            if (setupState.IsCompanyRegistered)
            {
                existing.Company.RegisteredAtUtc ??= DateTime.UtcNow;
            }

            if (!string.IsNullOrWhiteSpace(setupState.DeviceId))
            {
                existing.Device.DeviceId = setupState.DeviceId;
            }
            existing.Device.CreatedAtUtc ??= DateTime.UtcNow;

            var json = JsonSerializer.Serialize(existing, new JsonSerializerOptions
            {
                WriteIndented = true
            });

            await File.WriteAllTextAsync(ConfigPath, json, cancellationToken);
            return new ConfigWriteResult(true, "Configuration file written successfully.");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Permission denied writing config file");
            return new ConfigWriteResult(
                false,
                $"Permission denied writing {ConfigPath}. Run service with required privileges.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write config file");
            return new ConfigWriteResult(false, "Failed to write setup configuration.");
        }
    }

    private static async Task<PhoebusConfig> ReadConfigAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(ConfigPath))
        {
            return new PhoebusConfig();
        }

        var json = await File.ReadAllTextAsync(ConfigPath, cancellationToken);
        if (string.IsNullOrWhiteSpace(json))
        {
            return new PhoebusConfig();
        }

        return JsonSerializer.Deserialize<PhoebusConfig>(json) ?? new PhoebusConfig();
    }
}
