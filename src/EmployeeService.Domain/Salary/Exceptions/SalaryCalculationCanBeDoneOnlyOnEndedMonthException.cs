using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Salary.Exceptions;

public sealed class SalaryCalculationCanBeDoneOnlyOnEndedMonthException(YearMonth yearMonth)
    : DomainException("salary-calculation-can-be-done-only-on-ended-month", $"Salary calculation for {yearMonth} can be done only on ended month.");