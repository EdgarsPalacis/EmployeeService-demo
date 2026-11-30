using EmployeeService.Api.Common;

namespace EmployeeService.Api.Employees;

// Inside an employee: the period that covers today, with the rate in force today.
public sealed record CurrentEmploymentResource(
    Guid Id,
    DateOnly StartDate,
    DateOnly? EndDate,
    decimal HourlyRate);

// In the history list: a period with all its rates.
public sealed record EmploymentPeriodResource(
    Guid Id,
    DateOnly StartDate,
    DateOnly? EndDate,
    IReadOnlyList<EffectiveRateResource> HourlyRates) : Resource;