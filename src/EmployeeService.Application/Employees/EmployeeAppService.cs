using EmployeeService.Application.Common;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;

namespace EmployeeService.Application.Employees;

/// <summary>
/// Runs the employee operations: loads the aggregate, lets the domain do the work, and saves.
/// It holds no business rules of its own, apart from the checks that need the repository.
/// </summary>
public sealed class EmployeeAppService(IEmployeeRepository employeeRepository, EmploymentService employmentService)
{
    public async Task<Employee> JoinEmployeeAsync(JoinEmployeeCommand command, CancellationToken cancellationToken)
    {
        var existing = await employeeRepository.FindByPersonalCodeAsync(new PersonalCode(command.PersonalCode), cancellationToken);
        if (existing is not null) throw new PersonalCodeAlreadyRegisteredException(existing.Id);

        await EnsureEmailIsNotTakenAsync(command.Email, exceptEmployeeId: null, cancellationToken);

        var employee = Employee.Join(command.PersonalCode, command.FirstName, command.LastName, command.Email, command.StartDate, command.HourlyRate);

        employeeRepository.Add(employee);
        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    /// <summary>Page numbers start at 1. The API layer validates the page and the page size.</summary>
    public async Task<PagedList<Employee>> ListEmployeesAsync(int page, int pageSize, CancellationToken cancellationToken)
    {
        var employees = await employeeRepository.ListPageAsync((page - 1) * pageSize, pageSize, cancellationToken);
        var totalCount = await employeeRepository.CountAsync(cancellationToken);

        return new PagedList<Employee>(employees, page, pageSize, totalCount);
    }

    public Task<Employee> GetEmployeeAsync(Guid employeeId, CancellationToken cancellationToken) => LoadEmployeeAsync(employeeId, cancellationToken);

    public async Task<Employee> UpdateEmployeeAsync(Guid employeeId, UpdateEmployeeCommand command, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployeeAsync(employeeId, cancellationToken);

        // The update is a PUT and sends the email every time, so the employee's own email is not a duplicate.
        await EnsureEmailIsNotTakenAsync(command.Email, exceptEmployeeId: employee.Id, cancellationToken);

        employee.UpdateDetails(command.FirstName, command.LastName, command.Email);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    public async Task<Employee> LeaveEmployeeAsync(Guid employeeId, DateOnly endDate, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployeeAsync(employeeId, cancellationToken);

        // The domain service checks the rule that needs the employee's time entries.
        await employmentService.EnsureLeaveIsAllowedAsync(employee, endDate, cancellationToken);
        employee.Leave(endDate);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    public async Task<Employee> UndoLeaveAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployeeAsync(employeeId, cancellationToken);

        employee.UndoLeave();

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    public async Task<Employee> RejoinEmployeeAsync(Guid employeeId, DateOnly startDate, decimal hourlyRate, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployeeAsync(employeeId, cancellationToken);

        employee.Rejoin(startDate, hourlyRate);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    public async Task<Employee> ChangeRateAsync(Guid employeeId, DateOnly effectiveFrom, decimal hourlyRate, CancellationToken cancellationToken)
    {
        var employee = await LoadEmployeeAsync(employeeId, cancellationToken);

        // The domain service checks the rule that needs the salary calculations.
        await employmentService.EnsureRateChangeIsAllowedAsync(effectiveFrom, cancellationToken);
        employee.ChangeRate(effectiveFrom, hourlyRate);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }

    private async Task<Employee> LoadEmployeeAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await employeeRepository.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new EntityNotFoundException("Employee", employeeId);

    private async Task EnsureEmailIsNotTakenAsync(string email, Guid? exceptEmployeeId, CancellationToken cancellationToken)
    {
        if (await employeeRepository.EmailExistsAsync(new Email(email), exceptEmployeeId, cancellationToken))
            throw new EmailAlreadyRegisteredException();
    }
}
