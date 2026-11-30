namespace EmployeeService.Domain.Employees;

public interface IEmployeeRepository
{
    Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Employee>> ListPageAsync(int skip, int take, CancellationToken cancellationToken);

    Task<int> CountAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<Employee>> ListByIdsAsync(IReadOnlyList<Guid> ids, CancellationToken cancellationToken);
    
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken);
    
    Task<Employee?> FindByPersonalCodeAsync(PersonalCode personalCode, CancellationToken cancellationToken);
    
    Task<bool> EmailExistsAsync(Email email, Guid? exceptEmployeeId, CancellationToken cancellationToken);
    
    void Add(Employee employee);
    
    Task SaveChangesAsync(CancellationToken cancellationToken);
}