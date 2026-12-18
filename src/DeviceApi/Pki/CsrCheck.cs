namespace DeviceApi.Pki;

public enum CsrProblem
{
    None,
    Malformed,
    PolicyViolation
}

public sealed record CsrCheck(CsrProblem Problem, string? Message, string? PublicKeySha256)
{
    public bool IsValid => Problem == CsrProblem.None;

    public static CsrCheck Valid(string publicKeySha256) => new(CsrProblem.None, null, publicKeySha256);

    public static CsrCheck Malformed(string message) => new(CsrProblem.Malformed, message, null);

    public static CsrCheck PolicyViolation(string message) => new(CsrProblem.PolicyViolation, message, null);
}
