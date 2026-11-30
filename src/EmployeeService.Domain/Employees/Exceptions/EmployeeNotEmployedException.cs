using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class EmployeeNotEmployedException : DomainException
{
    private EmployeeNotEmployedException(string message) : base("employee-not-employed", message) {}

    public static EmployeeNotEmployedException NoOpenPeriod() => new("The employee has no open employment period.");

    public static EmployeeNotEmployedException OnDate(DateOnly date) => new($"The employee has no open employment at date {date:yyyy-MM-dd}");
}
