namespace EmployeeService.Domain.TimeEntries;

public interface ITimeEntryRepository
{
    Task<TimeEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The employee's entries of one day, for the overlap and daily-limit rules.</summary>
    Task<IReadOnlyList<TimeEntry>> ListByEmployeeAndDateAsync(Guid employeeId, DateOnly workDate, CancellationToken cancellationToken);

    /// <summary>All entries of the employee, oldest first.</summary>
    Task<IReadOnlyList<TimeEntry>> ListByEmployeeAsync(Guid employeeId, CancellationToken cancellationToken);

    /// <summary>The employee's entries with a work date from fromDate to toDate, both included, oldest first.</summary>
    Task<IReadOnlyList<TimeEntry>> ListByEmployeeAndDateRangeAsync(Guid employeeId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken);

    Task<IReadOnlyList<TimeEntry>> ListByDateRangeAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken);

    /// <summary>The latest day the employee has reported time for, or null if there are no entries.</summary>
    Task<DateOnly?> FindLatestWorkDateAsync(Guid employeeId, CancellationToken cancellationToken);

    void Add(TimeEntry timeEntry);

    void Remove(TimeEntry timeEntry);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}