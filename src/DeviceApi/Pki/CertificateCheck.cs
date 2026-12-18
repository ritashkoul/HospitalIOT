namespace DeviceApi.Pki;

public sealed record CertificateCheck(bool IsValid, string? FailureReason)
{
    public static CertificateCheck Valid() => new(true, null);

    public static CertificateCheck Invalid(string reason) => new(false, reason);
}
