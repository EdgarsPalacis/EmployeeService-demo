using EmployeeService.Application.Common;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;

namespace EmployeeService.Application.Employees;

internal static class EmployeeRepositoryExtensions
{
    public static async Task<Employee> GetRequiredAsync(this IEmployeeRepository employeeRepository, Guid employeeId, CancellationToken cancellationToken) =>
        await employeeRepository.GetByIdAsync(employeeId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Employee), employeeId);

    public static async Task EnsureEmailIsNotTakenAsync(this IEmployeeRepository employeeRepository, string email, Guid? exceptEmployeeId, CancellationToken cancellationToken)
    {
        if (await employeeRepository.EmailExistsAsync(new Email(email), exceptEmployeeId, cancellationToken))
            throw new EmailAlreadyRegisteredException();
    }
}
