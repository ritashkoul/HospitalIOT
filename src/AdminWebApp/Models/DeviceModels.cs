namespace AdminWebApp.Models;

public sealed record DeviceSummary(
    string DeviceId,
    string SerialNumber,
    string DeviceType,
    string Manufacturer,
    string Department,
    string Status);

public sealed record DeviceDetails(
    string DeviceId,
    string SerialNumber,
    string DeviceType,
    string Manufacturer,
    string HospitalId,
    string Department,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record DeviceCertificate(
    string CertificateType,
    string Thumbprint,
    string SerialNumber,
    string Issuer,
    string Subject,
    DateTimeOffset? ValidFrom,
    DateTimeOffset? ValidTo,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? RevokedAt);

public sealed record DeviceCertificates(string DeviceId, IReadOnlyList<DeviceCertificate> Certificates);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);

public sealed record DeviceFilter(string? HospitalId, string? Department, string? Status, int Page);
