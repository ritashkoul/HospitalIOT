using System.Security.Cryptography;
using DevSetup.Infrastructure;

namespace DevSetup.Pki;

public sealed class CertificateFactory(PkiFiles files, PassphraseStore passphrases)
{
    public async Task CreateRootCaAsync(CertificateAuthority authority)
    {
        // A new CA key would silently invalidate every certificate the old one signed.
        if (files.CaExists(authority))
        {
            throw new SetupException($"The {authority.Name} CA already exists. Delete {files.CaFolder(authority)} yourself if you really want a new one.");
        }

        var passphrase = passphrases.ChooseNew(authority);
        await FolderSecurity.CreatePrivateFolderAsync(files.CaFolder(authority));

        await OpenSsl.RunAsync(["genpkey", "-algorithm", "EC", "-pkeyopt", "ec_paramgen_curve:P-256",
            "-aes-256-cbc", "-pass", OpenSsl.PassphraseInput, "-out", files.CaKey(authority)], passphrase);

        await WithProfileFileAsync(CertificateProfile.RootCa, profileFile => OpenSsl.RunAsync(
        [
            "req", "-x509", "-new",
            "-key", files.CaKey(authority), "-passin", OpenSsl.PassphraseInput,
            "-subj", $"/CN={authority.CommonName}",
            "-days", CertificateProfile.RootCa.ValidDays.ToString(), "-sha256",
            "-set_serial", NewSerialNumber(),
            "-config", profileFile, "-extensions", CertificateProfile.ExtensionsSection,
            "-out", files.CaCertificate(authority)
        ], passphrase));
    }

    public async Task<string> IssueAsync(
        CertificateAuthority issuer,
        string commonName,
        CertificateProfile profile,
        string folder,
        string fileName)
    {
        var keyFile = Path.Combine(folder, $"{fileName}.key");
        var certificateFile = Path.Combine(folder, $"{fileName}.crt");
        var requestFile = Path.Combine(folder, $"{fileName}.csr");

        if (File.Exists(certificateFile))
        {
            throw new SetupException($"{certificateFile} already exists.");
        }
        if (!files.CaExists(issuer))
        {
            throw new SetupException($"The {issuer.Name} CA does not exist yet. Run: certificates");
        }

        var passphrase = await passphrases.GetExistingAsync(issuer);
        await FolderSecurity.CreatePrivateFolderAsync(folder);

        try
        {
            await OpenSsl.RunAsync(["genpkey", "-algorithm", "EC", "-pkeyopt", "ec_paramgen_curve:P-256", "-out", keyFile]);

            await WithProfileFileAsync(profile, async profileFile =>
            {
                await OpenSsl.RunAsync(["req", "-new", "-key", keyFile, "-subj", $"/CN={commonName}", "-config", profileFile, "-out", requestFile]);
                await OpenSsl.RunAsync(
                [
                    "x509", "-req", "-in", requestFile,
                    "-CA", files.CaCertificate(issuer), "-CAkey", files.CaKey(issuer), "-passin", OpenSsl.PassphraseInput,
                    "-days", profile.ValidDays.ToString(), "-sha256",
                    "-set_serial", NewSerialNumber(),
                    "-extfile", profileFile, "-extensions", CertificateProfile.ExtensionsSection,
                    "-out", certificateFile
                ], passphrase);
            });

            await OpenSsl.RunAsync(["verify", "-CAfile", files.CaCertificate(issuer), certificateFile]);
        }
        catch
        {
            File.Delete(certificateFile);
            File.Delete(keyFile);
            throw;
        }
        finally
        {
            File.Delete(requestFile);
        }

        return certificateFile;
    }

    private static async Task WithProfileFileAsync(CertificateProfile profile, Func<string, Task> action)
    {
        var profileFile = Path.Combine(Path.GetTempPath(), $"devsetup-{Guid.NewGuid():N}.cnf");
        await File.WriteAllTextAsync(profileFile, profile.ToOpenSslConfig());
        try
        {
            await action(profileFile);
        }
        finally
        {
            File.Delete(profileFile);
        }
    }

    // X.509 serial numbers should be unpredictable: 16 random bytes, top bit cleared so the number stays positive.
    private static string NewSerialNumber()
    {
        var serial = RandomNumberGenerator.GetBytes(16);
        serial[0] &= 0x7F;
        return $"0x{Convert.ToHexString(serial)}";
    }
}
