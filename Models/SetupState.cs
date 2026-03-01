namespace Phoebus.Setup.Models;

public class SetupState
{
    public string? DeviceId { get; set; }
    public string? CompanyName { get; set; }
    public string? Email { get; set; }
    public bool IsCompanyRegistered { get; set; }
    public DateTime? RegistrationAttemptedAtUtc { get; set; }
    public string? EffectiveHostname { get; set; }
    public DatabaseConfig? Database { get; set; }
    public string? DatabaseConnectionString { get; set; }
}
