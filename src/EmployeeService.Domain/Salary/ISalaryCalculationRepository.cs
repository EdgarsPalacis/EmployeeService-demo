namespace EmployeeService.Domain.Salary;

public interface ISalaryCalculationRepository
{
    Task<SalaryCalculation?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>All calculations, finalized and revoked, newest month first.</summary>
    Task<IReadOnlyList<SalaryCalculation>> ListAsync(CancellationToken cancellationToken);

    /// <summary>The calculations that contain at least one line of the employee, newest month first.</summary>
    Task<IReadOnlyList<SalaryCalculation>> ListByEmployeeIdAsync(Guid employeeId, CancellationToken cancellationToken);

    /// <summary>Whether the month has a finalized calculation, which locks it.</summary>
    Task<bool> FinalizedExistsAsync(YearMonth yearMonth, CancellationToken cancellationToken);

    /// <summary>The latest month that has a finalized calculation, or null if no month is finalized.</summary>
    Task<YearMonth?> FindLatestFinalizedMonthAsync(CancellationToken cancellationToken);

    void Add(SalaryCalculation salaryCalculation);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
