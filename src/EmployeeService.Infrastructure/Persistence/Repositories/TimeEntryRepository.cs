using EmployeeService.Domain.TimeEntries;
using Microsoft.EntityFrameworkCore;

namespace EmployeeService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Loads and saves time entries. It shares the request's AppDbContext with the other repositories,
/// so one SaveChangesAsync call saves everything changed during the request in a single transaction.
/// </summary>
internal sealed class TimeEntryRepository(AppDbContext dbContext) : ITimeEntryRepository
{
    public Task<TimeEntry?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.TimeEntries.SingleOrDefaultAsync(entry => entry.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TimeEntry>> ListByEmployeeAndDateAsync(Guid employeeId, DateOnly workDate, CancellationToken cancellationToken) =>
        await dbContext.TimeEntries
            .Where(entry => entry.EmployeeId == employeeId && entry.WorkDate == workDate)
            .OrderBy(entry => entry.TimeRange.From)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TimeEntry>> ListByEmployeeAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await dbContext.TimeEntries
            .Where(entry => entry.EmployeeId == employeeId)
            .OrderBy(entry => entry.WorkDate)
            .ThenBy(entry => entry.TimeRange.From)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TimeEntry>> ListByEmployeeAndDateRangeAsync(Guid employeeId, DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken) =>
        await dbContext.TimeEntries
            .Where(entry => entry.EmployeeId == employeeId && entry.WorkDate >= fromDate && entry.WorkDate <= toDate)
            .OrderBy(entry => entry.WorkDate)
            .ThenBy(entry => entry.TimeRange.From)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<TimeEntry>> ListByDateRangeAsync(DateOnly fromDate, DateOnly toDate, CancellationToken cancellationToken) =>
        await dbContext.TimeEntries
            .Where(entry => entry.WorkDate >= fromDate && entry.WorkDate <= toDate)
            .OrderBy(entry => entry.EmployeeId)
            .ThenBy(entry => entry.WorkDate)
            .ThenBy(entry => entry.TimeRange.From)
            .ToListAsync(cancellationToken);

    public Task<DateOnly?> FindLatestWorkDateAsync(Guid employeeId, CancellationToken cancellationToken) =>
        dbContext.TimeEntries
            .Where(entry => entry.EmployeeId == employeeId)
            .OrderByDescending(entry => entry.WorkDate)
            .Select(entry => (DateOnly?)entry.WorkDate)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(TimeEntry timeEntry) => dbContext.TimeEntries.Add(timeEntry);

    public void Remove(TimeEntry timeEntry) => dbContext.TimeEntries.Remove(timeEntry);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
