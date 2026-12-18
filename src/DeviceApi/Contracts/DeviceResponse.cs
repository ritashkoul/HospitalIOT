namespace DeviceApi.Contracts;

public sealed record DeviceResponse(
    string DeviceId,
    string SerialNumber,
    string DeviceType,
    string Manufacturer,
    string HospitalId,
    string Department,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);
