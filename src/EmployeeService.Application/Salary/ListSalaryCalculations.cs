using EmployeeService.Domain.SalaryCalculations;

namespace EmployeeService.Application.Salary;

public sealed record ListSalaryCalculationsQuery;

public sealed class ListSalaryCalculationsHandler(ISalaryCalculationRepository salaryCalculationRepository)
{
    public Task<IReadOnlyList<SalaryCalculation>> HandleAsync(ListSalaryCalculationsQuery query, CancellationToken cancellationToken) =>
        salaryCalculationRepository.ListAsync(cancellationToken);
}
