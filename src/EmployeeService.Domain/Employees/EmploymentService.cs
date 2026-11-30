using EmployeeService.Domain.Employees.Exceptions;
using EmployeeService.Domain.Salary;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Domain.Employees;

/// <summary>
/// The employment rules that an employee cannot check alone,
/// because they need the employee's time entries or the salary calculations.
/// The service only checks. The caller makes the change on the employee and saves.
/// </summary>
public sealed class EmploymentService(ITimeEntryRepository timeEntryRepository, ISalaryCalculationRepository salaryCalculationRepository)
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

    /// <summary>
    /// Checks that a new hourly rate would not change salary that is already finalized.
    /// A rate applies from its effective date onwards, so it must take effect
    /// after the last day of the latest finalized month, not merely outside one finalized month.
    /// Call it before <see cref="Employee.ChangeRate"/>, which checks the rules the employee can see alone.
    /// </summary>
    public async Task EnsureRateChangeIsAllowedAsync(DateOnly effectiveFrom, CancellationToken cancellationToken)
    {
        var latestFinalizedMonth = await salaryCalculationRepository.FindLatestFinalizedMonthAsync(cancellationToken);
        if (latestFinalizedMonth is not null && effectiveFrom <= latestFinalizedMonth.LastDay)
        {
            throw InvalidRateEffectiveDateException.NotAfterFinalizedMonth(latestFinalizedMonth.LastDay);
        }
    }
}
