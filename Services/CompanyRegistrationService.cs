using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Phoebus.Setup.Models;

namespace Phoebus.Setup.Services;

public interface ICompanyRegistrationService
{
    Task<CompanyRegistrationResult> RegisterAsync(
        string companyName,
        string email,
        string hostname,
        IReadOnlyList<string> ipAddresses,
        CancellationToken cancellationToken = default);
}

public sealed record CompanyRegistrationResult(bool Success, string Message);

public class CompanyRegistrationService(
    HttpClient httpClient,
    IDeviceIdentityService deviceIdentityService,
    SetupState setupState,
    ILogger<CompanyRegistrationService> logger) : ICompanyRegistrationService
{
    private readonly HttpClient _httpClient = httpClient;
    private readonly IDeviceIdentityService _deviceIdentityService = deviceIdentityService;
    private readonly SetupState _setupState = setupState;
    private readonly ILogger<CompanyRegistrationService> _logger = logger;

    private const string RegistrationUrl = "https://registration.phoebus.asia/newcompany";
    private const string ConfigDirectory = "/etc/phoebus";
    private const string ConfigPath = "/etc/phoebus/config.json";

    public async Task<CompanyRegistrationResult> RegisterAsync(
        string companyName,
        string email,
        string hostname,
        IReadOnlyList<string> ipAddresses,
        CancellationToken cancellationToken = default)
    {
        _setupState.RegistrationAttemptedAtUtc = DateTime.UtcNow;

        var deviceIdentity = await _deviceIdentityService.LoadOrCreateDeviceIdAsync(cancellationToken);
        if (!deviceIdentity.Success || string.IsNullOrWhiteSpace(deviceIdentity.DeviceId))
        {
            _setupState.IsCompanyRegistered = false;
            return new CompanyRegistrationResult(false, deviceIdentity.Message);
        }

        var payload = new
        {
            deviceId = deviceIdentity.DeviceId,
            companyName,
            email,
            device = new
            {
                hostname,
                ipAddresses,
                installedAtUtc = DateTime.UtcNow
            }
        };

        try
        {
            // Backend idempotency contract:
            // - Existing deviceId => update mutable company fields (name/email)
            // - New deviceId => create registration record
            var response = await _httpClient.PostAsJsonAsync(RegistrationUrl, payload, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Company registration failed with status code {StatusCode}",
                    response.StatusCode);

                await PersistCompanyAsync(companyName, email, isRegistered: false, cancellationToken);
                _setupState.IsCompanyRegistered = false;
                return new CompanyRegistrationResult(
                    false,
                    $"Registration failed (HTTP {(int)response.StatusCode}). You can continue setup and retry later.");
            }

            await PersistCompanyAsync(companyName, email, isRegistered: true, cancellationToken);
            _setupState.CompanyName = companyName;
            _setupState.Email = email;
            _setupState.IsCompanyRegistered = true;

            return new CompanyRegistrationResult(true, "Company registration saved successfully.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Company registration request failed");
            await PersistCompanyAsync(companyName, email, isRegistered: false, cancellationToken);
            _setupState.IsCompanyRegistered = false;
            return new CompanyRegistrationResult(
                false,
                "Registration service is unreachable. You can continue setup and retry later.");
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogError(ex, "Permission denied while persisting company registration details");
            _setupState.IsCompanyRegistered = false;
            return new CompanyRegistrationResult(
                false,
                "Registration attempt completed, but local config could not be updated due to permissions.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected company registration error");
            _setupState.IsCompanyRegistered = false;
            return new CompanyRegistrationResult(
                false,
                "Unexpected error during company registration. You can continue setup and retry later.");
        }
    }

    private async Task PersistCompanyAsync(
        string companyName,
        string email,
        bool isRegistered,
        CancellationToken cancellationToken)
    {
        var config = await ReadConfigAsync(cancellationToken);
        config.Company.CompanyName = companyName;
        config.Company.Email = email;
        if (isRegistered)
        {
            config.Company.RegisteredAtUtc = DateTime.UtcNow;
        }

        await WriteConfigAsync(config, cancellationToken);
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
