using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.TimeEntries;

public sealed record DeleteTimeEntryCommand(Guid EmployeeId, Guid TimeEntryId);

public sealed class DeleteTimeEntryHandler(ITimeEntryRepository timeEntryRepository, TimeReportService timeReportService)
{
    public async Task HandleAsync(DeleteTimeEntryCommand command, CancellationToken cancellationToken)
    {
        var timeEntry = await timeEntryRepository.GetRequiredAsync(command.EmployeeId, command.TimeEntryId, cancellationToken);

        await timeReportService.DeleteTimeAsync(timeEntry, cancellationToken);

        await timeEntryRepository.SaveChangesAsync(cancellationToken);
    }
}
