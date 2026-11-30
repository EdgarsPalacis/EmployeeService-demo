using EmployeeService.Application.Common;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.TimeEntries;

public sealed record ListTimeEntriesQuery(Guid EmployeeId);

public sealed class ListTimeEntriesHandler(IEmployeeRepository employeeRepository, ITimeEntryRepository timeEntryRepository)
{
    public async Task<IReadOnlyList<TimeEntry>> HandleAsync(ListTimeEntriesQuery query, CancellationToken cancellationToken)
    {
        var timeEntries = await timeEntryRepository.ListByEmployeeAsync(query.EmployeeId, cancellationToken);

        // Entries exist only for existing employees, so existence is checked only for an empty list.
        if (timeEntries.Count == 0 && !await employeeRepository.ExistsAsync(query.EmployeeId, cancellationToken))
            throw new EntityNotFoundException(nameof(Employee), query.EmployeeId);

        return timeEntries;
    }
}
