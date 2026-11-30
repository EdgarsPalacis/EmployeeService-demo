using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class EmploymentPeriodOverlapException(DateOnly startDate, DateOnly previousEndDate)
    : DomainException("employment-period-overlap",
        $"The start date {startDate:yyyy-MM-dd} must be after {previousEndDate:yyyy-MM-dd}, the end date of the previous employment period.");
