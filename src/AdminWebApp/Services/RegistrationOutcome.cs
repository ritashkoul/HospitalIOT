using AdminWebApp.Models;

namespace AdminWebApp.Services;

public sealed record RegistrationOutcome(
    DeviceDetails? Device,
    string? ErrorMessage,
    IReadOnlyDictionary<string, string[]> FieldErrors)
{
    public bool IsSuccess => Device is not null;
}
