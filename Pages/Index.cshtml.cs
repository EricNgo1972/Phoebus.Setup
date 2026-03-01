using Microsoft.AspNetCore.Mvc.RazorPages;
using Phoebus.Setup.Services;

namespace Phoebus.Setup.Pages;

public class IndexModel(IDeviceInfoService deviceInfoService) : PageModel
{
    private readonly IDeviceInfoService _deviceInfoService = deviceInfoService;

    public string Hostname { get; private set; } = string.Empty;
    public IReadOnlyList<string> IpAddresses { get; private set; } = [];
    public string HostnameUrl { get; private set; } = string.Empty;

    public void OnGet()
    {
        Hostname = _deviceInfoService.GetHostname();
        IpAddresses = _deviceInfoService.GetNonLoopbackIPv4Addresses();
        HostnameUrl = $"http://{Hostname}.local:8080";
    }
}
