using EmployeeService.Domain.Employees;

namespace EmployeeService.Application.Employees;

public sealed record GetEmployeeQuery(Guid EmployeeId);

public sealed class GetEmployeeHandler(IEmployeeRepository employeeRepository)
{
    public Task<Employee> HandleAsync(GetEmployeeQuery query, CancellationToken cancellationToken) =>
        employeeRepository.GetRequiredAsync(query.EmployeeId, cancellationToken);
}
