namespace DevSetup.Pki;

public sealed record CertificateAuthority(string Name, string CommonName, string FolderName, string PassphraseVariable)
{
    public static readonly CertificateAuthority Manufacturer =
        new("manufacturer", "MedTech Manufacturer Root CA", "manufacturer-ca", "PKI_MANUFACTURER_CA_PASSPHRASE");

    public static readonly CertificateAuthority Hospital =
        new("hospital", "Hospital Root CA", "hospital-ca", "PKI_HOSPITAL_CA_PASSPHRASE");
}
