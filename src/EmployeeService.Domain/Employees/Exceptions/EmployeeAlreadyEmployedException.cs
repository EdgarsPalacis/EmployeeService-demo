using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class EmployeeAlreadyEmployedException()
    : DomainException("employee-already-employed", "The employee already has an open employment period.");
