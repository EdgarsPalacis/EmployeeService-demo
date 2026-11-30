using EmployeeService.Domain.Employees;

namespace EmployeeService.Application.Employees;

public sealed record ChangeRateCommand(Guid EmployeeId, DateOnly EffectiveFrom, decimal HourlyRate);

public sealed class ChangeRateHandler(IEmployeeRepository employeeRepository, EmploymentService employmentService)
{
    public async Task<Employee> HandleAsync(ChangeRateCommand command, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetRequiredAsync(command.EmployeeId, cancellationToken);

        await employmentService.EnsureRateChangeIsAllowedAsync(command.EffectiveFrom, cancellationToken);
        employee.ChangeRate(command.EffectiveFrom, command.HourlyRate);

        await employeeRepository.SaveChangesAsync(cancellationToken);

        return employee;
    }
}
