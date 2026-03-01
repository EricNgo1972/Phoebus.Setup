using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Phoebus.Setup.Models;
using Phoebus.Setup.Services;

namespace Phoebus.Setup.Pages.Setup;

public class Step1DeviceModel(
    IDeviceInfoService deviceInfoService,
    IHostnameService hostnameService,
    SetupState setupState) : PageModel
{
    private readonly IDeviceInfoService _deviceInfoService = deviceInfoService;
    private readonly IHostnameService _hostnameService = hostnameService;
    private readonly SetupState _setupState = setupState;

    [BindProperty]
    public string NewHostname { get; set; } = string.Empty;

    public string CurrentHostname { get; private set; } = string.Empty;
    public bool CanChangeHostname => _hostnameService.CanChangeHostname;
    public string? ResultMessage { get; private set; }
    public bool IsSuccess { get; private set; }

    public void OnGet()
    {
        CurrentHostname = _deviceInfoService.GetHostname();
        NewHostname = CurrentHostname;
    }

    public async Task<IActionResult> OnPostApplyAsync(CancellationToken cancellationToken)
    {
        CurrentHostname = _deviceInfoService.GetHostname();
        if (!CanChangeHostname)
        {
            ResultMessage = "Device name changes are disabled in development environments.";
            IsSuccess = true;
            return Page();
        }

        try
        {
            var result = await _hostnameService.ApplyHostnameAsync(NewHostname, cancellationToken);
            ResultMessage = result.Message;
            IsSuccess = result.Success;
            NewHostname = result.AppliedHostname ?? NewHostname.Trim().ToLowerInvariant();

            if (result.Success)
            {
                _setupState.EffectiveHostname = result.AppliedHostname ?? NewHostname;
            }
        }
        catch (InvalidOperationException ex)
        {
            ResultMessage = ex.Message;
            IsSuccess = false;
        }

        return Page();
    }
}
