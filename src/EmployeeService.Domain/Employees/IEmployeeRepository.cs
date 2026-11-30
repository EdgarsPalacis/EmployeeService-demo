namespace EmployeeService.Domain.Employees;

public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>One page of all employees, ordered by last name, then first name.</summary>
    Task<IReadOnlyList<Employee>> ListPageAsync(int skip, int take, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Employee>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);
    
    /// <summary>Whether an employee with this id exists, without loading the aggregate.</summary>
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
    
    Task<Employee?> FindByPersonalCodeAsync(PersonalCode personalCode, CancellationToken cancellationToken);
    
    Task<bool> EmailExistsAsync(Email email, Guid? exceptEmployeeId, CancellationToken cancellationToken);
    
    void Add(Employee employee);
    
    Task SaveChangesAsync(CancellationToken cancellationToken);
}