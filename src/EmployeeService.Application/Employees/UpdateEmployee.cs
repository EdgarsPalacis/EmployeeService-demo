using EmployeeService.Domain.Employees;

namespace EmployeeService.Application.Employees;

public sealed record UpdateEmployeeCommand(
    Guid EmployeeId,
    string FirstName,
    string LastName,
    string Email);

public sealed class UpdateEmployeeHandler(IEmployeeRepository employeeRepository)
{
    public async Task<Employee> HandleAsync(UpdateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetRequiredAsync(command.EmployeeId, cancellationToken);

        // A PUT sends the email every time, so the employee's own email is not a duplicate.
        await employeeRepository.EnsureEmailIsNotTakenAsync(command.Email, exceptEmployeeId: employee.Id, cancellationToken);

        employee.UpdateDetails(command.FirstName, command.LastName, command.Email);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }
}
