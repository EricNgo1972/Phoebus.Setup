using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Phoebus.Setup.Services;

public interface IDeviceInfoService
{
    string GetHostname();
    IReadOnlyList<string> GetNonLoopbackIPv4Addresses();
}

public class DeviceInfoService : IDeviceInfoService
{
    public string GetHostname()
    {
        return Environment.MachineName;
    }

    public IReadOnlyList<string> GetNonLoopbackIPv4Addresses()
    {
        var addresses = NetworkInterface.GetAllNetworkInterfaces()
            .Where(nic => nic.OperationalStatus == OperationalStatus.Up)
            .SelectMany(nic => nic.GetIPProperties().UnicastAddresses)
            .Where(ua =>
                ua.Address.AddressFamily == AddressFamily.InterNetwork &&
                !ua.Address.Equals(System.Net.IPAddress.Loopback))
            .Select(ua => ua.Address.ToString())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(ip => ip, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return addresses;
    }
}
