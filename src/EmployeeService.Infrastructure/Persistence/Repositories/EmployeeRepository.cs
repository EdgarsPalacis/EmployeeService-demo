using EmployeeService.Domain.Employees;
using Microsoft.EntityFrameworkCore;

namespace EmployeeService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Loads and saves the Employee aggregate as a whole: an employee always comes
/// with its employment periods and their rate history.
/// </summary>
internal sealed class EmployeeRepository(AppDbContext dbContext) : IEmployeeRepository
{
    public Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Employees.SingleOrDefaultAsync(employee => employee.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Employee>> ListPageAsync(int skip, int take, CancellationToken cancellationToken) =>
        await dbContext.Employees
            .OrderBy(employee => employee.LastName)
            .ThenBy(employee => employee.FirstName)
            .ThenBy(employee => employee.Id)   // makes the order, and so the pages, stable for equal names
            .Skip(skip)
            .Take(take)
            .ToListAsync(cancellationToken);

    public Task<int> CountAsync(CancellationToken cancellationToken) => dbContext.Employees.CountAsync(cancellationToken);

    public async Task<IReadOnlyList<Employee>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken) =>
        await dbContext.Employees
            .Where(employee => ids.Contains(employee.Id))
            .ToListAsync(cancellationToken);

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.Employees.AnyAsync(employee => employee.Id == id, cancellationToken);

    public Task<Employee?> FindByPersonalCodeAsync(PersonalCode personalCode, CancellationToken cancellationToken) =>
        dbContext.Employees.SingleOrDefaultAsync(employee => employee.PersonalCode == personalCode, cancellationToken);

    public Task<bool> EmailExistsAsync(Email email, Guid? exceptEmployeeId, CancellationToken cancellationToken) =>
        dbContext.Employees.AnyAsync(
            employee => employee.Email == email && (exceptEmployeeId == null || employee.Id != exceptEmployeeId),
            cancellationToken);

    public void Add(Employee employee) => dbContext.Employees.Add(employee);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
