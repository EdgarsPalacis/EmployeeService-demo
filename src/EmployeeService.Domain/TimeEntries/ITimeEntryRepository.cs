namespace EmployeeService.Domain.TimeEntries;

public interface ITimeEntryRepository
{
    Task<TimeEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<TimeEntry>> ListByEmployeeAndDateAsync(Guid employeeId, DateOnly workDate, CancellationToken cancellationToken);

    Task<IReadOnlyList<TimeEntry>> ListByEmployeeAsync(Guid employeeId, CancellationToken cancellationToken);

    Task<IReadOnlyList<TimeEntry>> ListByEmployeeAndDateRangeAsync(Guid employeeId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken);

    Task<IReadOnlyList<TimeEntry>> ListByDateRangeAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken);

    Task<DateOnly?> FindLatestWorkDateAsync(Guid employeeId, CancellationToken cancellationToken);

    void Add(TimeEntry timeEntry);

    void Remove(TimeEntry timeEntry);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}