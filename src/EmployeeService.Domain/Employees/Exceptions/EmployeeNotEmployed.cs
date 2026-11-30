using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class EmployeeNotEmployed : DomainException
{
    private EmployeeNotEmployed(string message) : base("employee-not-employed", message) {}

    public static EmployeeNotEmployed NoOpenPeriod() => new("The employee has no open employment period.");
}
