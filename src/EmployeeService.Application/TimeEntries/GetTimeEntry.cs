using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.TimeEntries;

public sealed record GetTimeEntryQuery(Guid EmployeeId, Guid TimeEntryId);

public sealed class GetTimeEntryHandler(ITimeEntryRepository timeEntryRepository)
{
    public Task<TimeEntry> HandleAsync(GetTimeEntryQuery query, CancellationToken cancellationToken) =>
        timeEntryRepository.GetRequiredAsync(query.EmployeeId, query.TimeEntryId, cancellationToken);
}
