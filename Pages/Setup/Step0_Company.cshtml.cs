using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Phoebus.Setup.Models;
using Phoebus.Setup.Services;

namespace Phoebus.Setup.Pages.Setup;

public class Step0CompanyModel(
    ICompanyRegistrationService companyRegistrationService,
    IDeviceIdentityService deviceIdentityService,
    IDeviceInfoService deviceInfoService,
    SetupState setupState) : PageModel
{
    private readonly ICompanyRegistrationService _companyRegistrationService = companyRegistrationService;
    private readonly IDeviceIdentityService _deviceIdentityService = deviceIdentityService;
    private readonly IDeviceInfoService _deviceInfoService = deviceInfoService;
    private readonly SetupState _setupState = setupState;

    [BindProperty, Required]
    public string CompanyName { get; set; } = string.Empty;

    [BindProperty, Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    public string? DeviceId { get; private set; }
    public string? ResultMessage { get; private set; }
    public bool IsSuccess { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var identity = await _deviceIdentityService.LoadOrCreateDeviceIdAsync(cancellationToken);
        DeviceId = identity.DeviceId;

        CompanyName = _setupState.CompanyName ?? string.Empty;
        Email = _setupState.Email ?? string.Empty;
    }

    public async Task<IActionResult> OnPostRegisterAsync(CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var hostname = _deviceInfoService.GetHostname();
        var ipAddresses = _deviceInfoService.GetNonLoopbackIPv4Addresses();

        var result = await _companyRegistrationService.RegisterAsync(
            CompanyName.Trim(),
            Email.Trim(),
            hostname,
            ipAddresses,
            cancellationToken);

        DeviceId = _setupState.DeviceId;
        ResultMessage = result.Message;
        IsSuccess = result.Success;

        return Page();
    }
}
