using EmployeeService.Application.Common;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.SalaryCalculations;

namespace EmployeeService.Application.Salary;

public sealed record ListEmployeeSalaryCalculationsQuery(Guid EmployeeId);

public sealed class ListEmployeeSalaryCalculationsHandler(IEmployeeRepository employeeRepository, ISalaryCalculationRepository salaryCalculationRepository)
{
    public async Task<IReadOnlyList<SalaryCalculation>> HandleAsync(ListEmployeeSalaryCalculationsQuery query, CancellationToken cancellationToken)
    {
        var calculations = await salaryCalculationRepository.ListByEmployeeIdAsync(query.EmployeeId, cancellationToken);

        // Lines exist only for existing employees, so existence is checked only for an empty list.
        if (calculations.Count == 0 && !await employeeRepository.ExistsAsync(query.EmployeeId, cancellationToken))
            throw new EntityNotFoundException(nameof(Employee), query.EmployeeId);

        return calculations;
    }
}
