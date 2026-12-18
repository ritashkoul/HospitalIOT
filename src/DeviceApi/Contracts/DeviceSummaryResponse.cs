namespace DeviceApi.Contracts;

public sealed record DeviceSummaryResponse(
    string DeviceId,
    string SerialNumber,
    string DeviceType,
    string Manufacturer,
    string Department,
    string Status);
