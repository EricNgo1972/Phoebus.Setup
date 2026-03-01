using Phoebus.Setup.Models;
using Phoebus.Setup.Services;
using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://0.0.0.0:8080");

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole(options =>
{
    options.TimestampFormat = "yyyy-MM-dd HH:mm:ss.fff ";
    options.SingleLine = true;
});

builder.Services.AddRazorPages();
builder.Services.AddSingleton<SetupState>();
builder.Services.AddSingleton<IProcessRunner, ProcessRunner>();
builder.Services.AddSingleton<IDeviceInfoService, DeviceInfoService>();
builder.Services.AddSingleton<IHostnameService, HostnameService>();
builder.Services.AddSingleton<ISqlValidationService, SqlValidationService>();
builder.Services.AddSingleton<IConfigWriterService, ConfigWriterService>();
builder.Services.AddSingleton<IDeviceIdentityService, DeviceIdentityService>();
builder.Services.AddHttpClient<ICompanyRegistrationService, CompanyRegistrationService>();

var app = builder.Build();
var startupLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("Startup");

try
{
    var identityService = app.Services.GetRequiredService<IDeviceIdentityService>();
    var identityResult = await identityService.LoadOrCreateDeviceIdAsync();
    if (!identityResult.Success)
    {
        startupLogger.LogWarning("Device identity initialization failed: {Message}", identityResult.Message);
    }
}
catch (Exception ex)
{
    startupLogger.LogError(ex, "Unexpected error during startup device identity initialization");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    const string configPath = "/etc/phoebus/config.json";
    var isSetupPath = context.Request.Path.StartsWithSegments("/Setup");
    var isRoot = context.Request.Path == "/";

    if (await IsConfiguredAsync(configPath) && (isRoot || isSetupPath))
    {
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        context.Response.ContentType = "text/plain";
        await context.Response.WriteAsync(
            "This appliance is already configured. Remove /etc/phoebus/config.json to rerun setup.");
        return;
    }

    await next();
});

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();
app.MapRazorPages();

app.Run();

static async Task<bool> IsConfiguredAsync(string configPath)
{
    if (!File.Exists(configPath))
    {
        return false;
    }

    try
    {
        var json = await File.ReadAllTextAsync(configPath);
        if (string.IsNullOrWhiteSpace(json))
        {
            return false;
        }

        var config = JsonSerializer.Deserialize<PhoebusConfig>(json);
        return config?.Configured == true;
    }
    catch
    {
        return false;
    }
}
