using DeviceApi.Contracts;

namespace DeviceApi.Services;

public enum ProvisioningOutcome
{
    Provisioned,
    NotEligible,
    InvalidCsr,
    PolicyViolation,
    Conflict,
    CertificateAuthorityUnavailable,
    IssuanceFailed
}

public sealed record ProvisioningResult(ProvisioningOutcome Outcome, ProvisioningResponse? Response, string? Message)
{
    public static ProvisioningResult Provisioned(ProvisioningResponse response) => new(ProvisioningOutcome.Provisioned, response, null);

    public static ProvisioningResult Failed(ProvisioningOutcome outcome, string message) => new(outcome, null, message);
}
