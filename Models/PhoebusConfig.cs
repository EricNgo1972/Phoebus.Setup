namespace Phoebus.Setup.Models;

public class PhoebusConfig
{
    public bool Configured { get; set; }
    public DeviceSection Device { get; set; } = new();
    public CompanySection Company { get; set; } = new();
    public DatabaseSection Database { get; set; } = new();
}

public class DeviceSection
{
    public string? DeviceId { get; set; }
    public DateTime? CreatedAtUtc { get; set; }
}

public class CompanySection
{
    public string? CompanyName { get; set; }
    public string? Email { get; set; }
    public DateTime? RegisteredAtUtc { get; set; }
}

public class DatabaseSection
{
    public string? ConnectionString { get; set; }
}
