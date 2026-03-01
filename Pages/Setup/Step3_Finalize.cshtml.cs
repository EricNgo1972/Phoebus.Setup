using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Phoebus.Setup.Models;
using Phoebus.Setup.Services;

namespace Phoebus.Setup.Pages.Setup;

public class Step3FinalizeModel(
    SetupState setupState,
    IConfigWriterService configWriterService) : PageModel
{
    private readonly SetupState _setupState = setupState;
    private readonly IConfigWriterService _configWriterService = configWriterService;

    public string? ResultMessage { get; private set; }
    public bool IsSuccess { get; private set; }

    public IActionResult OnGet()
    {
        if (string.IsNullOrWhiteSpace(_setupState.DatabaseConnectionString))
        {
            return RedirectToPage("/Setup/Step2_Database");
        }

        return Page();
    }

    public async Task<IActionResult> OnPostFinalizeAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_setupState.DatabaseConnectionString))
        {
            return RedirectToPage("/Setup/Step2_Database");
        }

        var result = await _configWriterService.WriteAsync(_setupState, cancellationToken);
        IsSuccess = result.Success;
        ResultMessage = result.Message;

        return Page();
    }
}
