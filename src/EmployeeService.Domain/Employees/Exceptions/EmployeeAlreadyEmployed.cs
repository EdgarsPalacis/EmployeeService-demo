using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class EmployeeAlreadyEmployed()
    : DomainException("employee-already-employed", "The employee already has an open employment period.");
