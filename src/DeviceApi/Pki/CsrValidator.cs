using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace DeviceApi.Pki;

public static class CsrValidator
{
    private const string EcPublicKeyOid = "1.2.840.10045.2.1";
    private const string RsaPublicKeyOid = "1.2.840.113549.1.1.1";
    private static readonly string[] AllowedCurveOids = ["1.2.840.10045.3.1.7", "1.3.132.0.34"];

    public static CsrCheck Validate(string csrPem, string expectedDeviceId)
    {
        CertificateRequest request;
        try
        {
            request = CertificateRequest.LoadSigningRequestPem(csrPem, HashAlgorithmName.SHA256);
        }
        catch (CryptographicException)
        {
            return CsrCheck.Malformed("The CSR is not a valid PEM certificate request, or its signature is invalid.");
        }

        var expectedSubject = $"CN={expectedDeviceId}";
        if (request.SubjectName.Name != expectedSubject)
        {
            return CsrCheck.PolicyViolation($"The CSR must request the subject '{expectedSubject}'.");
        }

        if (!HasAllowedKey(request.PublicKey))
        {
            return CsrCheck.PolicyViolation("The CSR key must be EC P-256, EC P-384 or RSA with at least 2048 bits.");
        }

        var publicKeyHash = SHA256.HashData(request.PublicKey.ExportSubjectPublicKeyInfo());
        return CsrCheck.Valid(Convert.ToHexString(publicKeyHash));
    }

    private static bool HasAllowedKey(PublicKey publicKey)
    {
        switch (publicKey.Oid.Value)
        {
            case EcPublicKeyOid:
                using (var ec = publicKey.GetECDsaPublicKey())
                {
                    var curveOid = ec?.ExportParameters(false).Curve.Oid.Value;
                    return curveOid is not null && AllowedCurveOids.Contains(curveOid);
                }
            case RsaPublicKeyOid:
                using (var rsa = publicKey.GetRSAPublicKey())
                {
                    return rsa is { KeySize: >= 2048 };
                }
            default:
                return false;
        }
    }
}
