using EmployeeService.Domain.Employees;

namespace EmployeeService.Domain.Salary;

public sealed record SalaryCalculationLine(
    Guid EmployeeId,
    Guid EmploymentPeriodId,
    HourlyRate Rate,
    DateOnly FirstWorkDate,
    DateOnly LastWorkDate,
    int Minutes,
    Money Amount);