using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class InvalidEmploymentEndDate : DomainException
{
    private InvalidEmploymentEndDate(string message) : base("invalid-employment-end-date", message) {}

    public static InvalidEmploymentEndDate BeforeStartDate(DateOnly endDate, DateOnly startDate) =>
        new($"The end date {endDate:yyyy-MM-dd} cannot be before the start date {startDate:yyyy-MM-dd}.");
}
