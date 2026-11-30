using EmployeeService.Domain.Employees;
using EmployeeService.Domain.SalaryCalculations;
using EmployeeService.Domain.SalaryCalculations.Exceptions;

namespace EmployeeService.Domain.Tests.Salary;

public class SalaryCalculationTests
{
    private static readonly YearMonth May2026 = new(2026, 5);
    private static readonly DateOnly June1 = new(2026, 6, 1);
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 8, 0, 0, TimeSpan.Zero);

    private static SalaryCalculationLine Line(decimal amount) => new(
        EmployeeId: Guid.NewGuid(),
        EmploymentPeriodId: Guid.NewGuid(),
        Rate: new HourlyRate(15.50m),
        FirstWorkDate: new DateOnly(2026, 5, 4),
        LastWorkDate: new DateOnly(2026, 5, 29),
        Minutes: 600,
        Amount: new Money(amount));

    private static SalaryCalculation FinalizeMay(params SalaryCalculationLine[] lines) =>
        SalaryCalculation.Finalize(May2026, lines, June1, Now);

    [Fact]
    public void FinalizeCreatesAFinalizedCalculationForTheMonth()
    {
        var line = Line(155m);

        var calculation = FinalizeMay(line);

        Assert.NotEqual(Guid.Empty, calculation.Id);
        Assert.Equal(May2026, calculation.YearMonth);
        Assert.Equal(SalaryCalculationStatus.Finalized, calculation.Status);
        Assert.Equal(Now, calculation.FinalizedAt);
        Assert.Null(calculation.RevokedAt);
        Assert.Equal(line, Assert.Single(calculation.Lines));
    }

    [Fact]
    public void TotalIsTheSumOfTheLines()
    {
        var calculation = FinalizeMay(Line(155m), Line(46.50m), Line(0.01m));

        Assert.Equal(new Money(201.51m), calculation.Total);
    }

    [Fact]
    public void CalculationWithoutLinesHasAZeroTotal()
    {
        var calculation = FinalizeMay();

        Assert.Empty(calculation.Lines);
        Assert.Equal(Money.Zero, calculation.Total);
    }

    [Fact]
    public void MonthCanBeFinalizedFromTheFirstDayOfTheNextMonth()
    {
        var calculation = SalaryCalculation.Finalize(May2026, [], June1, Now);

        Assert.Equal(May2026, calculation.YearMonth);
    }

    [Theory]
    [InlineData(2026, 5, 31)]   // the last day of the month itself
    [InlineData(2026, 5, 1)]    // during the month
    [InlineData(2026, 4, 30)]   // before the month has started
    public void MonthThatHasNotEndedCannotBeFinalized(int year, int month, int day)
    {
        var today = new DateOnly(year, month, day);

        Assert.Throws<SalaryCalculationCanBeDoneOnlyOnEndedMonthException>(
            () => SalaryCalculation.Finalize(May2026, [], today, Now));
    }

    [Fact]
    public void RevokeMarksTheCalculationAsRevoked()
    {
        var calculation = FinalizeMay(Line(155m));
        var revokedAt = Now.AddDays(2);

        calculation.Revoke(revokedAt);

        Assert.Equal(SalaryCalculationStatus.Revoked, calculation.Status);
        Assert.Equal(revokedAt, calculation.RevokedAt);
    }

    [Fact]
    public void RevokeKeepsTheLinesAndTheTotal()
    {
        var calculation = FinalizeMay(Line(155m), Line(46.50m));

        calculation.Revoke(Now.AddDays(2));

        Assert.Equal(2, calculation.Lines.Count);
        Assert.Equal(new Money(201.50m), calculation.Total);
    }

    [Fact]
    public void RevokedCalculationCannotBeRevokedAgain()
    {
        var calculation = FinalizeMay();
        calculation.Revoke(Now.AddDays(2));

        Assert.Throws<SalaryCalculationAlreadyRevokedException>(() => calculation.Revoke(Now.AddDays(3)));
    }
}
