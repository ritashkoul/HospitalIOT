using DevSetup.Infrastructure;

namespace DevSetup.Pki;

// Asks for each CA passphrase at most once per run, and checks it opens the key before using it.
public sealed class PassphraseStore(PkiFiles files)
{
    private const int MinimumLength = 8;
    private readonly Dictionary<CertificateAuthority, string> m_Passphrases = [];

    public IReadOnlyDictionary<CertificateAuthority, string> Known => m_Passphrases;

    public string ChooseNew(CertificateAuthority authority)
    {
        var passphrase = FromEnvironment(authority);
        if (passphrase is null)
        {
            passphrase = ConsoleUi.ReadSecret($"Choose a passphrase for the {authority.Name} CA private key");
            if (ConsoleUi.ReadSecret("Repeat the passphrase") != passphrase)
            {
                throw new SetupException("The passphrases do not match.");
            }
        }

        if (passphrase.Length < MinimumLength)
        {
            throw new SetupException($"The passphrase must be at least {MinimumLength} characters.");
        }

        m_Passphrases[authority] = passphrase;
        return passphrase;
    }

    public async Task<string> GetExistingAsync(CertificateAuthority authority)
    {
        if (m_Passphrases.TryGetValue(authority, out var known))
        {
            return known;
        }

        var passphrase = FromEnvironment(authority) ?? ConsoleUi.ReadSecret($"Passphrase of the {authority.Name} CA private key");
        var check = await OpenSsl.TryRunAsync(["pkey", "-in", files.CaKey(authority), "-passin", OpenSsl.PassphraseInput, "-noout"], passphrase);
        if (!check.Succeeded)
        {
            throw new SetupException($"That passphrase does not open the {authority.Name} CA key.");
        }

        m_Passphrases[authority] = passphrase;
        return passphrase;
    }

    private static string? FromEnvironment(CertificateAuthority authority) =>
        Environment.GetEnvironmentVariable(authority.PassphraseVariable) is { Length: > 0 } value ? value : null;
}
