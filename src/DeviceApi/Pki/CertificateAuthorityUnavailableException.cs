namespace DeviceApi.Pki;

public sealed class CertificateAuthorityUnavailableException(string message, Exception? innerException = null)
    : Exception(message, innerException);
