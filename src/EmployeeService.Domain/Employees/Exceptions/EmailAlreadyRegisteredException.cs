using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class EmailAlreadyRegisteredException()
    : DomainException("email-already-registered", "An employee with this email is already registered.");