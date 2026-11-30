using EmployeeService.Api.Common;

namespace EmployeeService.Api.Employees;

public sealed record CurrentEmploymentResource(
    Guid Id,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal HourlyRate);

public sealed record EmploymentPeriodResource(
    Guid Id,
    DateOnly StartDate,
    DateOnly? EndDate,
    IReadOnlyList<EffectiveRateResource> HourlyRates) : Resource;