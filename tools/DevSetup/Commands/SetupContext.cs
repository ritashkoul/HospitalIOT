using DevSetup.Infrastructure;
using DevSetup.Pki;

namespace DevSetup.Commands;

public sealed class SetupContext
{
    public SetupContext(RepositoryLayout layout)
    {
        Layout = layout;
        Files = new PkiFiles(layout);
        Passphrases = new PassphraseStore(Files);
        Certificates = new CertificateFactory(Files, Passphrases);
    }

    public RepositoryLayout Layout { get; }
    public PkiFiles Files { get; }
    public PassphraseStore Passphrases { get; }
    public CertificateFactory Certificates { get; }
}
