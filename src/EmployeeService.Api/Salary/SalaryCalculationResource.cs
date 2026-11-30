using EmployeeService.Api.Common;

namespace EmployeeService.Api.Salary;

public sealed record SalaryCalculationResource(
    Guid Id,
    int Year,
    int Month,
    string Status,
    DateTimeOffset FinalizedAt,
    DateTimeOffset? RevokedAt,
    decimal Total,
    IReadOnlyList<SalaryCalculationLineResource> Lines) : Resource;

// One employee, one employment period, one hourly rate.
public sealed record SalaryCalculationLineResource(
    Guid EmployeeId,
    Guid EmploymentPeriodId,
    decimal HourlyRate,
    DateOnly FirstWorkDate,
    DateOnly LastWorkDate,
    int Minutes,
    decimal Amount);
