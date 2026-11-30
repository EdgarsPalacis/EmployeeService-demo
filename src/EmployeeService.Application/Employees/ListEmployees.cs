using EmployeeService.Application.Common;
using EmployeeService.Domain.Employees;

namespace EmployeeService.Application.Employees;

public sealed record ListEmployeesQuery(int Page, int PageSize);

public sealed class ListEmployeesHandler(IEmployeeRepository employeeRepository)
{
    public async Task<PagedList<Employee>> HandleAsync(ListEmployeesQuery query, CancellationToken cancellationToken)
    {
        var employees = await employeeRepository.ListPageAsync((query.Page - 1) * query.PageSize, query.PageSize, cancellationToken);
        var totalCount = await employeeRepository.CountAsync(cancellationToken);

        return new PagedList<Employee>(employees, query.Page, query.PageSize, totalCount);
    }
}
