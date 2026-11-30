using EmployeeService.Application.Common;
using EmployeeService.Domain.SalaryCalculations;

namespace EmployeeService.Application.Salary;

public sealed record RevokeSalaryCalculationCommand(Guid SalaryCalculationId);

public sealed class RevokeSalaryCalculationHandler(ISalaryCalculationRepository salaryCalculationRepository, RequestClock requestClock)
{
    public async Task<SalaryCalculation> HandleAsync(RevokeSalaryCalculationCommand command, CancellationToken cancellationToken)
    {
        var calculation = await salaryCalculationRepository.GetRequiredAsync(command.SalaryCalculationId, cancellationToken);

        calculation.Revoke(requestClock.ScopedUtcNow);
        await salaryCalculationRepository.SaveChangesAsync(cancellationToken);

        return calculation;
    }
}
