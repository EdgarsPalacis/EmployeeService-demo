using EmployeeService.Domain.SalaryCalculations;

namespace EmployeeService.Application.Salary;

public sealed record GetSalaryCalculationQuery(Guid SalaryCalculationId);

public sealed class GetSalaryCalculationHandler(ISalaryCalculationRepository salaryCalculationRepository)
{
    public Task<SalaryCalculation> HandleAsync(GetSalaryCalculationQuery query, CancellationToken cancellationToken) =>
        salaryCalculationRepository.GetRequiredAsync(query.SalaryCalculationId, cancellationToken);
}
