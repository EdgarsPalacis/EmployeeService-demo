using EmployeeService.Domain.Salary.Exceptions;

namespace EmployeeService.Domain.Salary;

public sealed class SalaryCalculation
{
    private readonly List<SalaryCalculationLine> _lines = [];

    private SalaryCalculation() {}

    public Guid Id { get; private set; }

    public YearMonth YearMonth { get; private set; } = null!;
    
    public SalaryCalculationStatus Status { get; private set; }

    public DateTimeOffset FinalizedAt { get; private set; }

    public DateTimeOffset? RevokedAt { get; private set; }

    public IReadOnlyList<SalaryCalculationLine> Lines => _lines;
    
    /// <summary>The sum of the line amounts. Each line is already rounded.</summary>
    public Money Total => SalaryCalculator.Total(_lines);

    public static void EnsureMonthHasEnded(YearMonth yearMonth, DateOnly today)
    {
        if (!yearMonth.HasEndedBy(today)) throw new SalaryCalculationCanBeDoneOnlyOnEndedMonthException(yearMonth);
    }

    public static SalaryCalculation Finalize(YearMonth yearMonth, IEnumerable<SalaryCalculationLine> salaryCalculationLines, DateOnly today, DateTimeOffset now)
    {
        EnsureMonthHasEnded(yearMonth, today);

        var salaryCalculation = new SalaryCalculation
        {
            Id = Guid.CreateVersion7(),
            YearMonth = yearMonth,
            Status = SalaryCalculationStatus.Finalized,
            FinalizedAt = now,
        };
        salaryCalculation._lines.AddRange(salaryCalculationLines);

        return salaryCalculation;
    }

    public void Revoke(DateTimeOffset now)
    {
        if (Status == SalaryCalculationStatus.Revoked) throw new SalaryCalculationAlreadyRevokedException(Id);

        Status = SalaryCalculationStatus.Revoked;
        RevokedAt = now;
    }
}