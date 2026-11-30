using EmployeeService.Domain.Employees;

namespace EmployeeService.Application.Employees;

public sealed record RejoinEmployeeCommand(Guid EmployeeId, DateOnly StartDate, decimal HourlyRate);

public sealed class RejoinEmployeeHandler(IEmployeeRepository employeeRepository)
{
    public async Task<Employee> HandleAsync(RejoinEmployeeCommand command, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetRequiredAsync(command.EmployeeId, cancellationToken);

        employee.Rejoin(command.StartDate, command.HourlyRate);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }
}
