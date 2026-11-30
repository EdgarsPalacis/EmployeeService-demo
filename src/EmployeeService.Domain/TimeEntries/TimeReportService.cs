using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;
using EmployeeService.Domain.Salary;
using EmployeeService.Domain.Salary.Exceptions;
using EmployeeService.Domain.TimeEntries.Exceptions;

namespace EmployeeService.Domain.TimeEntries;

/// <summary>
/// The rules of time reporting that one time entry cannot check alone,
/// because they need the employee, the employee's other entries of the day, or the salary calculations.
/// The service changes entries and the repository, but never saves: the caller owns the transaction.
/// </summary>
public sealed class TimeReportService(ITimeEntryRepository timeEntryRepository, ISalaryCalculationRepository salaryCalculationRepository)
{
    public async Task<TimeEntry> ReportTimeAsync(
        Employee employee,
        DateOnly workDate,
        TimeOnly fromTime,
        TimeOnly toTime,
        DateOnly today,
        int maxMinutesPerDay,
        CancellationToken cancellationToken)
    {
        if (workDate > today) throw new TimeEntryInFutureException(workDate);
        await EnsureMonthIsNotFinalizedAsync(workDate, cancellationToken);

        var newTimeEntry = employee.ReportTime(workDate, fromTime, toTime);
        var sameDayEntries = await timeEntryRepository.ListByEmployeeAndDateAsync(employee.Id, workDate, cancellationToken);

        EnsureNoOverlap(newTimeEntry.TimeRange, sameDayEntries);
        EnsureWithinDailyLimit(newTimeEntry.TimeRange, sameDayEntries, maxMinutesPerDay);

        timeEntryRepository.Add(newTimeEntry);
        return newTimeEntry;
    }

    /// <summary>
    /// Corrects the day and the times of an entry. The corrected entry must pass the same rules
    /// as a new one, checked against the employee's other entries of the day, not against itself.
    /// </summary>
    public async Task UpdateTimeAsync(
        Employee employee,
        TimeEntry timeEntry,
        DateOnly workDate,
        TimeOnly fromTime,
        TimeOnly toTime,
        DateOnly today,
        int maxMinutesPerDay,
        CancellationToken cancellationToken)
    {
        if (timeEntry.EmployeeId != employee.Id) throw new ArgumentException("The time entry belongs to another employee.", nameof(timeEntry));

        if (workDate > today) throw new TimeEntryInFutureException(workDate);

        // A correction changes the month the entry is in now, and the month it moves to.
        await EnsureMonthIsNotFinalizedAsync(timeEntry.WorkDate, cancellationToken);
        await EnsureMonthIsNotFinalizedAsync(workDate, cancellationToken);

        if (!employee.IsEmployedOn(workDate)) throw EmployeeNotEmployedException.OnDate(workDate);

        var newTimeRange = new TimeRange(fromTime, toTime);
        var sameDayEntries = await timeEntryRepository.ListByEmployeeAndDateAsync(employee.Id, workDate, cancellationToken);
        var otherEntries = sameDayEntries.Where(existing => existing.Id != timeEntry.Id).ToList();

        EnsureNoOverlap(newTimeRange, otherEntries);
        EnsureWithinDailyLimit(newTimeRange, otherEntries, maxMinutesPerDay);

        timeEntry.Update(workDate, newTimeRange);
    }

    /// <summary>
    /// Removes an entry, unless the salary of its month is finalized.
    /// </summary>
    public async Task DeleteTimeAsync(TimeEntry timeEntry, CancellationToken cancellationToken)
    {
        await EnsureMonthIsNotFinalizedAsync(timeEntry.WorkDate, cancellationToken);

        timeEntryRepository.Remove(timeEntry);
    }

    /// <summary>
    /// The month lock: once the salary of a month is finalized, the time entries it was calculated from
    /// cannot change. Revoking the salary calculation opens the month again.
    /// </summary>
    private async Task EnsureMonthIsNotFinalizedAsync(DateOnly workDate, CancellationToken cancellationToken)
    {
        var month = YearMonth.Of(workDate);
        if (await salaryCalculationRepository.FinalizedExistsAsync(month, cancellationToken))
        {
            throw new MonthFinalizedException(month);
        }
    }

    private static void EnsureNoOverlap(TimeRange timeRange, IReadOnlyList<TimeEntry> existingEntries)
    {
        if (existingEntries.Any(existing => existing.TimeRange.Overlaps(timeRange)))
        {
            throw new TimeEntryOverlapException(timeRange);
        }
    }

    private static void EnsureWithinDailyLimit(TimeRange newTimeRange, IReadOnlyList<TimeEntry> existingEntries, int maxMinutesPerDay)
    {
        var totalMinutes = existingEntries.Sum(existing => existing.TimeRange.Minutes);
        if (totalMinutes + newTimeRange.Minutes > maxMinutesPerDay)
        {
            throw new DailyLimitExceededException(maxMinutesPerDay);
        }
    }
}
