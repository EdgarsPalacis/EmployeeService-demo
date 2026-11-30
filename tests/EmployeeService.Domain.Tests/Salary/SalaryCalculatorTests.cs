using EmployeeService.Domain.Employees;
using EmployeeService.Domain.SalaryCalculations;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Domain.Tests.Salary;

public class SalaryCalculatorTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);

    private static Employee JoinAnna(decimal hourlyRate = 15.50m) =>
        Employee.Join("010190-12345", "Anna", "Ozola", "anna@inbox.lv", Start, hourlyRate);

    private static DateOnly May(int day) => new(2026, 5, day);

    private static TimeEntry Worked(Employee employee, DateOnly workDate, int fromHour, int fromMinute, int toHour, int toMinute) =>
        employee.ReportTime(workDate, new TimeOnly(fromHour, fromMinute), new TimeOnly(toHour, toMinute));

    [Fact]
    public void NoTimeEntriesGiveNoLines()
    {
        var lines = SalaryCalculator.Calculate(JoinAnna(), []);

        Assert.Empty(lines);
    }

    [Fact]
    public void EntriesOfOnePeriodAndOneRateBecomeOneLine()
    {
        var anna = JoinAnna();
        TimeEntry[] entries =
        [
            Worked(anna, May(4), 9, 0, 12, 0),    // 3 hours
            Worked(anna, May(5), 9, 0, 17, 0)     // 8 hours
        ];

        var line = Assert.Single(SalaryCalculator.Calculate(anna, entries));

        Assert.Equal(anna.Id, line.EmployeeId);
        Assert.Equal(Assert.Single(anna.EmploymentPeriods).Id, line.EmploymentPeriodId);
        Assert.Equal(new HourlyRate(15.50m), line.Rate);
        Assert.Equal(May(4), line.FirstWorkDate);
        Assert.Equal(May(5), line.LastWorkDate);
        Assert.Equal(660, line.Minutes);
        Assert.Equal(new Money(170.50m), line.Amount);   // 11 hours at 15.50
    }

    [Fact]
    public void RateChangeWithinTheRangeGivesOneLinePerRate()
    {
        var anna = JoinAnna();
        anna.ChangeRate(May(16), 17m);
        TimeEntry[] entries =
        [
            Worked(anna, May(15), 9, 0, 10, 0),
            Worked(anna, May(18), 9, 0, 10, 0)
        ];

        var lines = SalaryCalculator.Calculate(anna, entries);

        Assert.Equal(2, lines.Count);
        Assert.Equal(new HourlyRate(15.50m), lines[0].Rate);
        Assert.Equal(new Money(15.50m), lines[0].Amount);
        Assert.Equal(new HourlyRate(17m), lines[1].Rate);
        Assert.Equal(new Money(17m), lines[1].Amount);
        Assert.Equal(lines[0].EmploymentPeriodId, lines[1].EmploymentPeriodId);
    }

    [Fact]
    public void EntryOnTheDayARateTakesEffectIsPaidAtTheNewRate()
    {
        var anna = JoinAnna();
        anna.ChangeRate(May(16), 17m);
        TimeEntry[] entries = [Worked(anna, May(16), 9, 0, 10, 0)];

        var line = Assert.Single(SalaryCalculator.Calculate(anna, entries));

        Assert.Equal(new HourlyRate(17m), line.Rate);
    }

    [Fact]
    public void RejoinWithinTheRangeGivesOneLinePerEmploymentPeriod()
    {
        var anna = JoinAnna();
        anna.Leave(May(10));
        anna.Rejoin(May(20), 15.50m);
        TimeEntry[] entries =
        [
            Worked(anna, May(8), 9, 0, 10, 0),
            Worked(anna, May(21), 9, 0, 10, 0)
        ];

        var lines = SalaryCalculator.Calculate(anna, entries);

        Assert.Equal(2, lines.Count);
        Assert.NotEqual(lines[0].EmploymentPeriodId, lines[1].EmploymentPeriodId);
        Assert.Equal(May(8), lines[0].FirstWorkDate);
        Assert.Equal(May(21), lines[1].FirstWorkDate);
    }

    [Fact]
    public void AmountIsRoundedOncePerLineNotPerEntry()
    {
        // 20 minutes at 15.55 is 5.1833. Rounded per entry, three of them would give 15.54.
        var anna = JoinAnna(15.55m);
        TimeEntry[] entries =
        [
            Worked(anna, May(4), 9, 0, 9, 20),
            Worked(anna, May(5), 9, 0, 9, 20),
            Worked(anna, May(6), 9, 0, 9, 20)
        ];

        var line = Assert.Single(SalaryCalculator.Calculate(anna, entries));

        Assert.Equal(60, line.Minutes);
        Assert.Equal(new Money(15.55m), line.Amount);
    }

    [Fact]
    public void HalfACentIsRoundedUp()
    {
        // One minute at 0.30 per hour is exactly 0.005.
        var anna = JoinAnna(0.30m);
        TimeEntry[] entries = [Worked(anna, May(4), 9, 0, 9, 1)];

        var line = Assert.Single(SalaryCalculator.Calculate(anna, entries));

        Assert.Equal(new Money(0.01m), line.Amount);
    }
}
