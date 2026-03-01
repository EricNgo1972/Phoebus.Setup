using System.Text.Json;
using Microsoft.Extensions.Logging;
using Phoebus.Setup.Models;

namespace Phoebus.Setup.Services;

public interface IDeviceIdentityService
{
    Task<DeviceIdentityResult> LoadOrCreateDeviceIdAsync(CancellationToken cancellationToken = default);
}

public sealed record DeviceIdentityResult(bool Success, string? DeviceId, string Message);

public class DeviceIdentityService(
    ILogger<DeviceIdentityService> logger,
    SetupState setupState) : IDeviceIdentityService
{
    private readonly ILogger<DeviceIdentityService> _logger = logger;
    private readonly SetupState _setupState = setupState;
    private const string ConfigDirectory = "/etc/phoebus";
    private const string ConfigPath = "/etc/phoebus/config.json";

    public async Task<DeviceIdentityResult> LoadOrCreateDeviceIdAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var config = await ReadConfigAsync(cancellationToken);
            var existingDeviceId = config.Device.DeviceId;
            if (Guid.TryParse(existingDeviceId, out _))
            {
                _setupState.DeviceId = existingDeviceId;
                _setupState.CompanyName = config.Company.CompanyName;
                _setupState.Email = config.Company.Email;
                _setupState.IsCompanyRegistered = config.Company.RegisteredAtUtc.HasValue;

                _logger.LogInformation("Reusing persisted DeviceId: {DeviceId}", existingDeviceId);
                return new DeviceIdentityResult(true, existingDeviceId, "Existing DeviceId loaded.");
            }

            var newDeviceId = Guid.NewGuid().ToString();
            config.Device.DeviceId = newDeviceId;
            config.Device.CreatedAtUtc ??= DateTime.UtcNow;
            await WriteConfigAsync(config, cancellationToken);

            _setupState.DeviceId = newDeviceId;

            _logger.LogInformation("Generated and persisted new DeviceId: {DeviceId}", newDeviceId);
            return new DeviceIdentityResult(true, newDeviceId, "New DeviceId created and persisted.");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Permission denied while reading or writing config file for DeviceId");
            return new DeviceIdentityResult(
                false,
                _setupState.DeviceId,
                "Permission denied while persisting DeviceId. Verify service privileges.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load or create DeviceId");
            return new DeviceIdentityResult(false, _setupState.DeviceId, "Failed to load or create DeviceId.");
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

    private static async Task WriteConfigAsync(PhoebusConfig config, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(ConfigDirectory);

        var json = JsonSerializer.Serialize(config, new JsonSerializerOptions
        {
            WriteIndented = true
        });

        await File.WriteAllTextAsync(ConfigPath, json, cancellationToken);
    }
}
