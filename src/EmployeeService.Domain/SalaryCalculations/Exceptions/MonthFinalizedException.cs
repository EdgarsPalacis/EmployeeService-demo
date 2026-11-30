using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.SalaryCalculations.Exceptions;

public sealed class MonthFinalizedException(YearMonth yearMonth)
    : DomainException("month-finalized",
        $"The salary for {yearMonth} is finalized, so its time entries cannot be added, changed or deleted. Revoke the salary calculation first.");
