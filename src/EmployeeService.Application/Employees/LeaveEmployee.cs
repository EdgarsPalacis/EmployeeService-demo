using EmployeeService.Domain.Employees;

namespace EmployeeService.Application.Employees;

public sealed record LeaveEmployeeCommand(Guid EmployeeId, DateOnly EndDate);

public sealed class LeaveEmployeeHandler(IEmployeeRepository employeeRepository, EmploymentService employmentService)
{
    public async Task<Employee> HandleAsync(LeaveEmployeeCommand command, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetRequiredAsync(command.EmployeeId, cancellationToken);

        await employmentService.EnsureLeaveIsAllowedAsync(employee, command.EndDate, cancellationToken);
        employee.Leave(command.EndDate);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }
}
