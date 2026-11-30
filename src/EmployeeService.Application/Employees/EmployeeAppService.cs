using EmployeeService.Application.Common;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;

namespace EmployeeService.Application.Employees;

/// <summary>
/// Runs the employee operations: loads the aggregate, lets the domain do the work, and saves.
/// It holds no business rules of its own, apart from the checks that need the repository.
/// </summary>
public sealed class EmployeeAppService(IEmployeeRepository employeeRepository)
{
    public async Task<Employee> JoinEmployee(JoinEmployeeCommand command, CancellationToken cancellationToken)
    {
        var existing = await employeeRepository.FindByPersonalCodeAsync(new PersonalCode(command.PersonalCode), cancellationToken);
        if (existing is not null) throw new PersonalCodeAlreadyRegisteredException(existing.Id);

        await EnsureEmailIsNotTaken(command.Email, exceptEmployeeId: null, cancellationToken);

        var employee = Employee.Join(command.PersonalCode, command.FirstName, command.LastName, command.Email, command.StartDate, command.HourlyRate);

        employeeRepository.Add(employee);
        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    public Task<Employee> GetEmployee(Guid employeeId, CancellationToken cancellationToken) => LoadEmployee(employeeId, cancellationToken);

    public async Task<Employee> UpdateEmployee(Guid employeeId, UpdateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployee(employeeId, cancellationToken);

        // The update is a PUT and sends the email every time, so the employee's own email is not a duplicate.
        await EnsureEmailIsNotTaken(command.Email, exceptEmployeeId: employee.Id, cancellationToken);

        employee.UpdateDetails(command.FirstName, command.LastName, command.Email);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    public async Task<Employee> LeaveEmployee(Guid employeeId, DateOnly endDate, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployee(employeeId, cancellationToken);

        employee.Leave(endDate);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    public async Task<Employee> UndoLeave(Guid employeeId, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployee(employeeId, cancellationToken);

        employee.UndoLeave();

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    public async Task<Employee> RejoinEmployee(Guid employeeId, DateOnly startDate, decimal hourlyRate, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployee(employeeId, cancellationToken);

        employee.Rejoin(startDate, hourlyRate);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    public async Task<Employee> ChangeRate(Guid employeeId, DateOnly effectiveFrom, decimal hourlyRate, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployee(employeeId, cancellationToken);

        employee.ChangeRate(effectiveFrom, hourlyRate);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    private async Task<Employee> LoadEmployee(Guid employeeId, CancellationToken cancellationToken) =>
        await employeeRepository.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new EntityNotFoundException("Employee", employeeId);

    private async Task EnsureEmailIsNotTaken(string email, Guid? exceptEmployeeId, CancellationToken cancellationToken)
    {
        if (await employeeRepository.EmailExistsAsync(new Email(email), exceptEmployeeId, cancellationToken))
            throw new EmailAlreadyRegisteredException();
    }
}
