using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class PersonalCodeAlreadyRegisteredException(Guid existingEmployeeId)
    : DomainException("personal-code-already-registered", "An employee with this personal code is already registered.")
{
    public Guid ExistingEmployeeId { get; } = existingEmployeeId;
}