using EmployeeService.Domain.Employees;

namespace EmployeeService.Application.Employees;

public sealed record UndoLeaveCommand(Guid EmployeeId);

public sealed class UndoLeaveHandler(IEmployeeRepository employeeRepository)
{
    public async Task<Employee> HandleAsync(UndoLeaveCommand command, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetRequiredAsync(command.EmployeeId, cancellationToken);

        employee.UndoLeave();

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }
}
