using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Salary.Exceptions;

public sealed class SalaryCalculationAlreadyExistsException(YearMonth yearMonth)
    : DomainException("salary-calculation-already-exists", $"Salary calculation for {yearMonth} has already been finalized.");