using System.ComponentModel.DataAnnotations;
using DeviceApi.Entities;

namespace DeviceApi.Contracts;

public sealed record DeviceListQuery
{
    public const int MaxPageSize = 100;

    [MaxLength(50)]
    public string? HospitalId { get; init; }

    [MaxLength(50)]
    public string? Department { get; init; }

    public DeviceStatus? Status { get; init; }

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; init; } = 20;
}
