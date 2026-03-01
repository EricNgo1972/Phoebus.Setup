using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using Microsoft.Extensions.Logging;

namespace Phoebus.Setup.Services;

public interface IHostnameService
{
    bool CanChangeHostname { get; }
    bool IsValid(string hostname, out string validationMessage);
    Task<HostnameUpdateResult> ApplyHostnameAsync(string newHostname, CancellationToken cancellationToken = default);
}

public sealed record HostnameUpdateResult(bool Success, string Message, string? AppliedHostname = null);

public partial class HostnameService : IHostnameService
{
    private readonly IProcessRunner _processRunner;
    private readonly ILogger<HostnameService> _logger;

    private static readonly Regex HostnameRegex = ValidHostnameRegex();
    public bool CanChangeHostname { get; } = RuntimeInformation.IsOSPlatform(OSPlatform.Linux);

    public HostnameService(
        IProcessRunner processRunner,
        ILogger<HostnameService> logger)
    {
        _processRunner = processRunner;
        _logger = logger;
        _logger.LogInformation(
            "Hostname service platform detected: {OSDescription}. CanChangeHostname={CanChangeHostname}",
            RuntimeInformation.OSDescription,
            CanChangeHostname);
    }

    public bool IsValid(string hostname, out string validationMessage)
    {
        validationMessage = string.Empty;

        if (string.IsNullOrWhiteSpace(hostname))
        {
            validationMessage = "Hostname is required.";
            return false;
        }

        if (hostname.Contains(' '))
        {
            validationMessage = "Hostname cannot contain spaces.";
            return false;
        }

        if (!HostnameRegex.IsMatch(hostname))
        {
            validationMessage = "Hostname can contain only lowercase letters, numbers, and dashes.";
            return false;
        }

        return true;
    }

    public async Task<HostnameUpdateResult> ApplyHostnameAsync(
        string newHostname,
        CancellationToken cancellationToken = default)
    {
        if (!CanChangeHostname)
        {
            _logger.LogWarning(
                "Blocked hostname change attempt on non-Linux platform: {OSDescription}",
                RuntimeInformation.OSDescription);
            throw new InvalidOperationException("Hostname changes are only supported on Linux appliances.");
        }

        var normalizedHostname = NormalizeHostname(newHostname);

        if (!IsValid(normalizedHostname, out var message))
        {
            return new HostnameUpdateResult(false, message);
        }

        try
        {
            _logger.LogInformation("Applying hostname change to '{Hostname}'", normalizedHostname);

            var setHostResult = await _processRunner.RunAsync(
                "hostnamectl",
                ["set-hostname", normalizedHostname],
                cancellationToken);

            if (!setHostResult.IsSuccess)
            {
                var details = GetFriendlyError(setHostResult.StdErr);
                _logger.LogError("Failed to set hostname: {Details}", details);
                return new HostnameUpdateResult(false, details);
            }

            var restartAvahiResult = await _processRunner.RunAsync(
                "systemctl",
                ["restart", "avahi-daemon"],
                cancellationToken);

            if (!restartAvahiResult.IsSuccess)
            {
                var details = GetFriendlyError(restartAvahiResult.StdErr);
                _logger.LogError("Hostname updated but avahi restart failed: {Details}", details);
                return new HostnameUpdateResult(
                    false,
                    $"Hostname changed but avahi restart failed. {details}");
            }

            return new HostnameUpdateResult(
                true,
                $"Device is now accessible at http://{normalizedHostname}.local:8080",
                normalizedHostname);
        }
        catch (OperationCanceledException)
        {
            return new HostnameUpdateResult(false, "Hostname update canceled.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while applying hostname");
            return new HostnameUpdateResult(false, "Unexpected error while applying hostname.");
        }
    }

    private static string GetFriendlyError(string stderr)
    {
        if (string.IsNullOrWhiteSpace(stderr))
        {
            return "Operation failed. Please verify service permissions.";
        }

        var trimmed = stderr.Trim();
        if (trimmed.Contains("Access denied", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("not permitted", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("permission denied", StringComparison.OrdinalIgnoreCase))
        {
            return "Permission denied. Ensure the service runs with privileges to change hostname.";
        }

        return trimmed;
    }

    private static string NormalizeHostname(string hostname)
    {
        return hostname.Trim().ToLowerInvariant();
    }

    [GeneratedRegex("^[a-z0-9-]+$")]
    private static partial Regex ValidHostnameRegex();
}
