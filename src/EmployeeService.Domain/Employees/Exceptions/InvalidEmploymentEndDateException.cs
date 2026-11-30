using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class InvalidEmploymentEndDateException : DomainException
{
    private InvalidEmploymentEndDateException(string message) : base("invalid-employment-end-date", message) {}

    public static InvalidEmploymentEndDateException BeforeStartDate(DateOnly endDate, DateOnly startDate) =>
        new($"The end date {endDate:yyyy-MM-dd} cannot be before the start date {startDate:yyyy-MM-dd}.");
}
