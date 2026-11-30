using EmployeeService.Application.Common;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.TimeEntries;

internal static class TimeEntryRepositoryExtensions
{
    public static async Task<TimeEntry> GetRequiredAsync(this ITimeEntryRepository timeEntryRepository, Guid employeeId, Guid timeEntryId, CancellationToken cancellationToken)
    {
        var timeEntry = await timeEntryRepository.GetByIdAsync(timeEntryId, cancellationToken);

        // An entry of another employee is reported as not found.
        if (timeEntry is null || timeEntry.EmployeeId != employeeId)
            throw new EntityNotFoundException(nameof(TimeEntry), timeEntryId);

        return timeEntry;
    }
}
