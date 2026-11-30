using EmployeeService.Domain.Salary;

namespace EmployeeService.Domain.Tests.Salary;

/// <summary>
/// A salary calculation repository that keeps the calculations in a list,
/// so the domain services can be tested without a database.
/// </summary>
internal sealed class FakeSalaryCalculationRepository : ISalaryCalculationRepository
{
    private readonly List<SalaryCalculation> _calculations = [];

    /// <summary>Adds a finalized calculation without lines for the month, which locks it.</summary>
    public SalaryCalculation Finalize(YearMonth month)
    {
        var calculation = SalaryCalculation.Finalize(month, [], month.LastDay.AddDays(1), DateTimeOffset.UnixEpoch);
        _calculations.Add(calculation);

        return calculation;
    }

    public Task<SalaryCalculation?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(_calculations.SingleOrDefault(calculation => calculation.Id == id));

    public Task<IReadOnlyList<SalaryCalculation>> ListAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<SalaryCalculation> calculations = _calculations
            .OrderByDescending(calculation => calculation.YearMonth.FirstDay)
            .ToList();

        return Task.FromResult(calculations);
    }

    public Task<IReadOnlyList<SalaryCalculation>> ListByEmployeeIdAsync(Guid employeeId, CancellationToken cancellationToken)
    {
        IReadOnlyList<SalaryCalculation> calculations = _calculations
            .Where(calculation => calculation.Lines.Any(line => line.EmployeeId == employeeId))
            .OrderByDescending(calculation => calculation.YearMonth.FirstDay)
            .ToList();

        return Task.FromResult(calculations);
    }

    public Task<bool> FinalizedExistsAsync(YearMonth yearMonth, CancellationToken cancellationToken) =>
        Task.FromResult(_calculations.Any(calculation =>
            calculation.YearMonth == yearMonth && calculation.Status == SalaryCalculationStatus.Finalized));

    public Task<YearMonth?> FindLatestFinalizedMonthAsync(CancellationToken cancellationToken) =>
        Task.FromResult(_calculations
            .Where(calculation => calculation.Status == SalaryCalculationStatus.Finalized)
            .OrderByDescending(calculation => calculation.YearMonth.FirstDay)
            .Select(calculation => calculation.YearMonth)
            .FirstOrDefault());

    public void Add(SalaryCalculation salaryCalculation) => _calculations.Add(salaryCalculation);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
