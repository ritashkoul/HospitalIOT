namespace DeviceApi.Pki;

public sealed class ManufacturerCaOptions
{
    public const string SectionName = "ManufacturerCa";

    public string CertificatePath { get; set; } = string.Empty;
}

public sealed class HospitalCaOptions
{
    public const string SectionName = "HospitalCa";

    public string CertificatePath { get; set; } = string.Empty;
    public string KeyPath { get; set; } = string.Empty;
    public string KeyPassphrase { get; set; } = string.Empty;
    public string OpenSslPath { get; set; } = "openssl";
    public int CertificateValidityDays { get; set; } = 365;
}
