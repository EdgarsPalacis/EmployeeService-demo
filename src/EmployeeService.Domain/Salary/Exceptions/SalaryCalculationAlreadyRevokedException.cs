using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Salary.Exceptions;

public sealed class SalaryCalculationAlreadyRevokedException(Guid salaryCalculationId)
    : DomainException("salary-calculation-has-already-been-revoked",
        $"Salary calculation with ID {salaryCalculationId} has already been revoked.");
