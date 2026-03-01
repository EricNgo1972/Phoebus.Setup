using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Phoebus.Setup.Models;
using Phoebus.Setup.Services;

namespace Phoebus.Setup.Pages.Setup;

public class Step2DatabaseModel(
    ISqlValidationService sqlValidationService,
    SetupState setupState) : PageModel
{
    private readonly ISqlValidationService _sqlValidationService = sqlValidationService;
    private readonly SetupState _setupState = setupState;

    [BindProperty]
    public DatabaseConfig Input { get; set; } = new();

    public string? TestMessage { get; private set; }
    public string? CreateMessage { get; private set; }
    public string? ServerVersion { get; private set; }
    public bool CanCreateDatabase { get; private set; }
    public bool ConnectionReady { get; private set; }

    public void OnGet()
    {
        if (_setupState.Database is not null)
        {
            Input = _setupState.Database;
            ConnectionReady = !string.IsNullOrWhiteSpace(_setupState.DatabaseConnectionString);
        }
    }

    public async Task<IActionResult> OnPostTestAsync(CancellationToken cancellationToken)
    {
        NormalizeInput();
        if (!ValidateInput())
        {
            return Page();
        }

        var result = await _sqlValidationService.TestConnectionAsync(Input, cancellationToken);
        TestMessage = result.Message;
        ServerVersion = result.ServerVersion;

        if (result.Success && result.DatabaseExists == true)
        {
            _setupState.Database = Input;
            _setupState.DatabaseConnectionString = Input.BuildConnectionString();
            ConnectionReady = true;
        }
        else if (result.Success && result.DatabaseExists == false)
        {
            CanCreateDatabase = true;
        }

        return Page();
    }

    public async Task<IActionResult> OnPostCreateDatabaseAsync(CancellationToken cancellationToken)
    {
        NormalizeInput();
        if (!ValidateInput())
        {
            return Page();
        }

        var result = await _sqlValidationService.CreateDatabaseAsync(Input, cancellationToken);
        CreateMessage = result.Message;

        if (result.Success)
        {
            _setupState.Database = Input;
            _setupState.DatabaseConnectionString = Input.BuildConnectionString();
            ConnectionReady = true;
        }

        return Page();
    }

    private bool ValidateInput()
    {
        if (string.IsNullOrWhiteSpace(Input.Host) ||
            string.IsNullOrWhiteSpace(Input.Username) ||
            string.IsNullOrWhiteSpace(Input.Password) ||
            string.IsNullOrWhiteSpace(Input.DatabaseName))
        {
            TestMessage = "All fields are required.";
            return false;
        }

        if (Input.Port <= 0 || Input.Port > 65535)
        {
            TestMessage = "Port must be between 1 and 65535.";
            return false;
        }

        return true;
    }

    private void NormalizeInput()
    {
        Input.Host = Input.Host.Trim();
        Input.Username = Input.Username.Trim();
        Input.DatabaseName = Input.DatabaseName.Trim();
    }
}
