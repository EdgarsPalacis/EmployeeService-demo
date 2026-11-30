namespace EmployeeService.Domain.SalaryCalculations;

public interface ISalaryCalculationRepository
{
    Task<SalaryCalculation?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<SalaryCalculation>> ListAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SalaryCalculation>> ListByEmployeeIdAsync(Guid employeeId, CancellationToken cancellationToken);

    Task<bool> FinalizedExistsAsync(YearMonth yearMonth, CancellationToken cancellationToken);

    Task<YearMonth?> FindLatestFinalizedMonthAsync(CancellationToken cancellationToken);

    void Add(SalaryCalculation salaryCalculation);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
