using System.Security.Cryptography.X509Certificates;

namespace PumpSimulator;

public sealed class PumpFiles(string folder)
{
    public string Folder { get; } = folder;

    public string ManufacturerCertificate => Path.Combine(Folder, "idevid.crt");
    public string ManufacturerKey => Path.Combine(Folder, "idevid.key");
    public string OperationalKey => Path.Combine(Folder, "operational.key");
    public string OperationalCsr => Path.Combine(Folder, "operational.csr");
    public string OperationalCertificate => Path.Combine(Folder, "operational.crt");
    public string HospitalCaCertificate => Path.Combine(Folder, "hospital-ca.crt");

    public static PumpFiles For(SimulatorOptions options) =>
        new(options.PumpFolder ?? Path.Combine(FindRepositoryRoot(), "pki", "out", "pumps", options.SerialNumber));

    public X509Certificate2 LoadManufacturerIdentity()
    {
        using var fromPem = X509Certificate2.CreateFromPemFile(ManufacturerCertificate, ManufacturerKey);
        // Windows TLS cannot use an in-memory key, so the certificate is re-imported to give the key a key store.
        return X509CertificateLoader.LoadPkcs12(fromPem.Export(X509ContentType.Pkcs12), password: null);
    }

    private static string FindRepositoryRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "HospitalIoT.slnx")))
            {
                return folder.FullName;
            }
        }

        throw new InvalidOperationException("Could not find the HospitalIoT repository folder. Use --pump-folder.");
    }
}
