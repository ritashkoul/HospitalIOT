namespace DeviceApi.Entities;

public class Device
{
    public Guid Id { get; set; }

    // PostgreSQL generates this value; null! stops EF from sending one.
    public string DeviceId { get; set; } = null!;

    public string SerialNumber { get; set; } = string.Empty;
    public string DeviceType { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string HospitalId { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public DeviceStatus Status { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }

    public uint Version { get; set; }

    public List<DeviceCertificate> Certificates { get; set; } = [];
}
