using EmployeeService.Domain.Employees;

namespace EmployeeService.Domain.SalaryCalculations;

public sealed record SalaryCalculationLine(
    Guid EmployeeId,
    Guid EmploymentPeriodId,
    HourlyRate Rate,
    DateOnly FirstWorkDate,
    DateOnly LastWorkDate,
    int Minutes,
    Money Amount);