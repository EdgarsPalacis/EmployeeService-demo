using EmployeeService.Application.Common;
using EmployeeService.Application.Employees;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.TimeEntries;

public sealed record ReportTimeCommand(
    Guid EmployeeId,
    DateOnly WorkDate,
    TimeOnly FromTime,
    TimeOnly ToTime);

public sealed class ReportTimeHandler(
    IEmployeeRepository employeeRepository,
    ITimeEntryRepository timeEntryRepository,
    TimeReportService timeReportService,
    RequestClock requestClock,
    TimeReportingSettings timeReportingSettings)
{
    public async Task<TimeEntry> HandleAsync(ReportTimeCommand command, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetRequiredAsync(command.EmployeeId, cancellationToken);

        var timeEntry = await timeReportService.ReportTimeAsync(
            employee, command.WorkDate, command.FromTime, command.ToTime,
            requestClock.Today, timeReportingSettings.MaxMinutesPerDay, cancellationToken);

        await timeEntryRepository.SaveChangesAsync(cancellationToken);

        return timeEntry;
    }
}
