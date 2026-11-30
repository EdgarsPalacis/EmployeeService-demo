using EmployeeService.Domain.Employees;

namespace EmployeeService.Domain.Salary;

/// <summary>
/// The salary of one employee for one employment period at one hourly rate:
/// the minutes worked, and the amount, rounded once for the whole line.
/// </summary>
public sealed record SalaryCalculationLine(
    Guid EmployeeId,
    Guid EmploymentPeriodId,
    HourlyRate Rate,
    DateOnly FirstWorkDate,
    DateOnly LastWorkDate,
    int Minutes,
    Money Amount);