using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Domain.Tests.TimeEntries;

/// <summary>
/// A time entry repository that keeps the entries in a list, so the domain service
/// can be tested without a database. An added entry is visible to later queries at once.
/// </summary>
internal sealed class FakeTimeEntryRepository : ITimeEntryRepository
{
    private readonly List<TimeEntry> _entries = [];

    public IReadOnlyList<TimeEntry> Entries => _entries;

    public int SaveCount { get; private set; }

    public Task<TimeEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_entries.SingleOrDefault(entry => entry.Id == id));

    public Task<IReadOnlyList<TimeEntry>> ListByEmployeeAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        IReadOnlyList<TimeEntry> entries = _entries
            .Where(entry => entry.EmployeeId == employeeId)
            .OrderBy(entry => entry.WorkDate)
            .ThenBy(entry => entry.TimeRange.From)
            .ToList();

        return Task.FromResult(entries);
    }

    public Task<IReadOnlyList<TimeEntry>> ListByEmployeeAndDateRangeAsync(Guid employeeId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)
    {
        IReadOnlyList<TimeEntry> entries = _entries
            .Where(entry => entry.EmployeeId == employeeId && entry.WorkDate >= fromDate && entry.WorkDate <= toDate)
            .OrderBy(entry => entry.WorkDate)
            .ThenBy(entry => entry.TimeRange.From)
            .ToList();

        return Task.FromResult(entries);
    }

    public Task<IReadOnlyList<TimeEntry>> ListByDateRangeAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken)
    {
        IReadOnlyList<TimeEntry> entries = _entries
            .Where(entry => entry.WorkDate >= fromDate && entry.WorkDate <= toDate)
            .OrderBy(entry => entry.EmployeeId)
            .ThenBy(entry => entry.WorkDate)
            .ThenBy(entry => entry.TimeRange.From)
            .ToList();

        return Task.FromResult(entries);
    }

    public Task<DateOnly?> FindLatestWorkDateAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var workDates = _entries.Where(entry => entry.EmployeeId == employeeId).Select(entry => entry.WorkDate).ToList();

        return Task.FromResult<DateOnly?>(workDates.Count == 0 ? null : workDates.Max());
    }

    public Task<IReadOnlyList<TimeEntry>> ListByEmployeeAndDateAsync(Guid employeeId, DateOnly workDate, CancellationToken cancellationToken)
    {
        IReadOnlyList<TimeEntry> sameDay = _entries
            .Where(entry => entry.EmployeeId == employeeId && entry.WorkDate == workDate)
            .ToList();

        return Task.FromResult(sameDay);
    }

    public void Add(TimeEntry timeEntry) => _entries.Add(timeEntry);

    public void Remove(TimeEntry timeEntry) => _entries.Remove(timeEntry);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        SaveCount++;

        return Task.CompletedTask;
    }
}
