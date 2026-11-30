using EmployeeService.Application.Common;
using EmployeeService.Application.Employees;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.TimeEntries;

public sealed record UpdateTimeEntryCommand(
    Guid EmployeeId,
    Guid TimeEntryId,
    DateOnly WorkDate,
    TimeOnly FromTime,
    TimeOnly ToTime);

public sealed class UpdateTimeEntryHandler(
    IEmployeeRepository employeeRepository,
    ITimeEntryRepository timeEntryRepository,
    TimeReportService timeReportService,
    RequestClock requestClock,
    TimeReportingSettings timeReportingSettings)
{
    public async Task<TimeEntry> HandleAsync(UpdateTimeEntryCommand command, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetRequiredAsync(command.EmployeeId, cancellationToken);
        var timeEntry = await timeEntryRepository.GetRequiredAsync(command.EmployeeId, command.TimeEntryId, cancellationToken);

        await timeReportService.UpdateTimeAsync(
            employee, timeEntry, command.WorkDate, command.FromTime, command.ToTime,
            requestClock.Today, timeReportingSettings.MaxMinutesPerDay, cancellationToken);

        await timeEntryRepository.SaveChangesAsync(cancellationToken);

        return timeEntry;
    }
}
