using EmployeeService.Domain.Employees.Exceptions;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Domain.Employees;

/// <summary>
/// The employment rules that an employee cannot check alone, because they need the employee's time entries.
/// The service only checks. The caller makes the change on the employee and saves.
/// </summary>
public sealed class EmploymentService(ITimeEntryRepository timeEntryRepository)
{
    /// <summary>
    /// Checks that the employee's reported time allows the employment to end on the given date.
    /// The end date cannot be earlier than the last day the employee has reported time for,
    /// because that time would then lie outside any employment period.
    /// Call it before <see cref="Employee.Leave"/>, which checks the rules the employee can see alone.
    /// </summary>
    public async Task EnsureLeaveIsAllowedAsync(Employee employee, DateOnly endDate, CancellationToken cancellationToken)
    {
        // Without an open period there is nothing to end; Employee.Leave reports that.
        var hasOpenPeriod = employee.EmploymentPeriods.Any(period => period.IsOpen);
        if (!hasOpenPeriod) return;

        var lastWorkDate = await timeEntryRepository.FindLatestWorkDateAsync(employee.Id, cancellationToken);
        if (lastWorkDate is not null && endDate < lastWorkDate)
        {
            throw InvalidEmploymentEndDateException.BeforeLastTimeEntry(endDate, lastWorkDate.Value);
        }
    }
}
