using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;

namespace EmployeeService.Application.Employees;

public sealed record JoinEmployeeCommand(
    string PersonalCode,
    string FirstName,
    string LastName,
    string Email,
    DateOnly StartDate,
    decimal HourlyRate);

public sealed class JoinEmployeeHandler(IEmployeeRepository employeeRepository)
{
    public async Task<Employee> HandleAsync(JoinEmployeeCommand command, CancellationToken cancellationToken)
    {
        var existing = await employeeRepository.FindByPersonalCodeAsync(new PersonalCode(command.PersonalCode), cancellationToken);
        if (existing is not null) throw new PersonalCodeAlreadyRegisteredException(existing.Id);

        await employeeRepository.EnsureEmailIsNotTakenAsync(command.Email, exceptEmployeeId: null, cancellationToken);

        var employee = Employee.Join(command.PersonalCode, command.FirstName, command.LastName, command.Email, command.StartDate, command.HourlyRate);

        employeeRepository.Add(employee);
        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }
}
