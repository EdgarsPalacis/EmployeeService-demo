using EmployeeService.Application.Common;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.TimeEntries;

/// <summary>
/// Runs the time entry operations: loads what the operation needs, lets the domain decide, and saves.
/// </summary>
public sealed class TimeEntryAppService(
    IEmployeeRepository employeeRepository,
    ITimeEntryRepository timeEntryRepository,
    TimeReportService timeReportService,
    RequestClock requestClock,
    TimeReportingSettings timeReportingSettings)
{
    public async Task<IReadOnlyList<TimeEntry>> ListTimeEntriesAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var timeEntries = await timeEntryRepository.ListByEmployeeAsync(employeeId, cancellationToken);

        // Entries can only exist for an existing employee, so the employee is checked only when the list is empty:
        // an unknown employee is "not found", an employee who has reported nothing is an empty list.
        if (timeEntries.Count == 0 && !await employeeRepository.ExistsAsync(employeeId, cancellationToken))
            throw new EntityNotFoundException(nameof(Employee), employeeId);

        return timeEntries;
    }

    public async Task<TimeEntry> GetTimeEntryAsync(Guid employeeId, Guid timeEntryId, CancellationToken cancellationToken)
    {
        var timeEntry = await timeEntryRepository.GetByIdAsync(timeEntryId, cancellationToken);

        // An entry of another employee is reported as not found:
        // the URL names an entry that does not exist under this employee.
        if (timeEntry is null || timeEntry.EmployeeId != employeeId)
            throw new EntityNotFoundException(nameof(TimeEntry), timeEntryId);

        return timeEntry;
    }

    public async Task<TimeEntry> ReportTimeAsync(ReportTimeCommand command, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployeeAsync(command.EmployeeId, cancellationToken);

        var timeEntry = await timeReportService.ReportTimeAsync(
            employee, command.WorkDate, command.FromTime, command.ToTime,
            requestClock.Today, timeReportingSettings.MaxMinutesPerDay, cancellationToken);

        await timeEntryRepository.SaveChangesAsync(cancellationToken);

        return timeEntry;
    }

    public async Task<TimeEntry> UpdateTimeEntryAsync(UpdateTimeEntryCommand command, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployeeAsync(command.EmployeeId, cancellationToken);
        var timeEntry = await GetTimeEntryAsync(command.EmployeeId, command.TimeEntryId, cancellationToken);

        await timeReportService.UpdateTimeAsync(
            employee, timeEntry, command.WorkDate, command.FromTime, command.ToTime,
            requestClock.Today, timeReportingSettings.MaxMinutesPerDay, cancellationToken);

        await timeEntryRepository.SaveChangesAsync(cancellationToken);

        return timeEntry;
    }

    public async Task DeleteTimeEntryAsync(Guid employeeId, Guid timeEntryId, CancellationToken cancellationToken)
    {
        var timeEntry = await GetTimeEntryAsync(employeeId, timeEntryId, cancellationToken);

        await timeReportService.DeleteTimeAsync(timeEntry, cancellationToken);

        await timeEntryRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task<Employee> LoadEmployeeAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await employeeRepository.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Employee), employeeId);
}
