using DeviceApi.Contracts;

namespace DeviceApi.Services;

public sealed record RegistrationResult(DeviceResponse? Device, string? ConflictMessage)
{
    public bool IsSuccess => Device is not null;

    public static RegistrationResult Registered(DeviceResponse device) => new(device, null);

    public static RegistrationResult Conflict(string message) => new(null, message);
}
