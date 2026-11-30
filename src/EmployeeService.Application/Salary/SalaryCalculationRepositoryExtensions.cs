using EmployeeService.Application.Common;
using EmployeeService.Domain.Salary;

namespace EmployeeService.Application.Salary;

internal static class SalaryCalculationRepositoryExtensions
{
    public static async Task<SalaryCalculation> GetRequiredAsync(this ISalaryCalculationRepository salaryCalculationRepository, Guid salaryCalculationId, CancellationToken cancellationToken) =>
        await salaryCalculationRepository.GetByIdAsync(salaryCalculationId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(SalaryCalculation), salaryCalculationId);
}
