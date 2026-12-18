using DevSetup.Infrastructure;

namespace DevSetup.Pki;

public sealed class PkiFiles(RepositoryLayout layout)
{
    public string CaFolder(CertificateAuthority authority) => layout.CaFolder(authority.FolderName);
    public string CaKey(CertificateAuthority authority) => Path.Combine(CaFolder(authority), "ca.key");
    public string CaCertificate(CertificateAuthority authority) => Path.Combine(CaFolder(authority), "ca.crt");

    public string PumpFolder(string serialNumber) => layout.PumpFolder(serialNumber);

    public string ServiceFolder(string name) => layout.ServiceFolder(name);
    public string ServiceCertificate(string name) => Path.Combine(ServiceFolder(name), $"{name}.crt");

    public bool CaExists(CertificateAuthority authority) => File.Exists(CaKey(authority));
}
