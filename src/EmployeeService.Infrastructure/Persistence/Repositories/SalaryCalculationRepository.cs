using EmployeeService.Domain.Salary;
using Microsoft.EntityFrameworkCore;

namespace EmployeeService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Loads and saves the SalaryCalculation aggregate as a whole: a calculation always comes with its lines.
/// </summary>
internal sealed class SalaryCalculationRepository(AppDbContext dbContext) : ISalaryCalculationRepository
{
    public Task<SalaryCalculation?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.SalaryCalculations.SingleOrDefaultAsync(calculation => calculation.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SalaryCalculation>> ListAsync(CancellationToken cancellationToken) =>
        await dbContext.SalaryCalculations
            .OrderByDescending(calculation => calculation.YearMonth)
            .ThenByDescending(calculation => calculation.Id)
            .ToListAsync(cancellationToken);

    public async Task<IReadOnlyList<SalaryCalculation>> ListByEmployeeIdAsync(Guid employeeId, CancellationToken cancellationToken) =>
        await dbContext.SalaryCalculations
            .Where(calculation => calculation.Lines.Any(line => line.EmployeeId == employeeId))
            .OrderByDescending(calculation => calculation.YearMonth)
            .ThenByDescending(calculation => calculation.Id)
            .ToListAsync(cancellationToken);

    public Task<bool> FinalizedExistsAsync(YearMonth yearMonth, CancellationToken cancellationToken) =>
        dbContext.SalaryCalculations.AnyAsync(
            calculation => calculation.YearMonth == yearMonth && calculation.Status == SalaryCalculationStatus.Finalized,
            cancellationToken);

    public Task<YearMonth?> FindLatestFinalizedMonthAsync(CancellationToken cancellationToken) =>
        dbContext.SalaryCalculations
            .Where(calculation => calculation.Status == SalaryCalculationStatus.Finalized)
            .OrderByDescending(calculation => calculation.YearMonth)
            .Select(calculation => calculation.YearMonth)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(SalaryCalculation salaryCalculation) => dbContext.SalaryCalculations.Add(salaryCalculation);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => dbContext.SaveChangesAsync(cancellationToken);
}
