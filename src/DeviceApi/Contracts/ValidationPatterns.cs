namespace DeviceApi.Contracts;

public static class ValidationPatterns
{
    // '/', '+' and '#' are reserved in MQTT topics, which these values become part of.
    public const string SimpleIdentifier = "^[A-Za-z0-9-]+$";
    public const string SimpleIdentifierMessage = "Only letters, digits and '-' are allowed.";

    public const string Sha256Thumbprint = "^[0-9A-Fa-f]{64}$";
    public const string Sha256ThumbprintMessage = "Must be a SHA-256 thumbprint: exactly 64 hexadecimal characters.";

    public const string CertificateSerialNumber = "^[0-9A-Fa-f]+$";
    public const string CertificateSerialNumberMessage = "Must be hexadecimal.";

    public const string DeviceId = "^DEVICE-[0-9]+$";
}
