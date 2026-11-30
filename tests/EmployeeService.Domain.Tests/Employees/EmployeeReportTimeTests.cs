using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Domain.Tests.Employees;

public class EmployeeReportTimeTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly March31 = new(2026, 3, 31);
    private static readonly DateOnly May1 = new(2026, 5, 1);

    private static readonly TimeOnly Nine = new(9, 0);
    private static readonly TimeOnly Noon = new(12, 0);

    private static Employee JoinAnna() =>
        Employee.Join("010190-12345", "Anna", "Ozola", "anna@inbox.lv", Start, 15.50m);

    [Fact]
    public void ReportTimeCreatesAnEntryForTheEmployee()
    {
        var anna = JoinAnna();

        var entry = anna.ReportTime(new DateOnly(2026, 2, 10), Nine, Noon);

        Assert.NotEqual(Guid.Empty, entry.Id);
        Assert.Equal(anna.Id, entry.EmployeeId);
        Assert.Equal(new DateOnly(2026, 2, 10), entry.WorkDate);
        Assert.Equal(new TimeRange(Nine, Noon), entry.TimeRange);
        Assert.Equal(180, entry.Minutes);
    }

    [Fact]
    public void EachEntryGetsItsOwnId()
    {
        var anna = JoinAnna();

        Assert.NotEqual(anna.ReportTime(Start, Nine, Noon).Id, anna.ReportTime(Start, Nine, Noon).Id);
    }

    [Fact]
    public void TimeCanBeReportedOnTheFirstDayOfEmployment()
    {
        var entry = JoinAnna().ReportTime(Start, Nine, Noon);

        Assert.Equal(Start, entry.WorkDate);
    }

    [Fact]
    public void TimeCannotBeReportedBeforeTheEmploymentStarts()
    {
        var anna = JoinAnna();

        Assert.Throws<EmployeeNotEmployedException>(() => anna.ReportTime(Start.AddDays(-1), Nine, Noon));
    }

    [Fact]
    public void TimeCanBeReportedOnTheLastDayOfEmployment()
    {
        var anna = JoinAnna();
        anna.Leave(March31);

        var entry = anna.ReportTime(March31, Nine, Noon);

        Assert.Equal(March31, entry.WorkDate);
    }

    [Fact]
    public void TimeCannotBeReportedAfterTheEmploymentEnded()
    {
        var anna = JoinAnna();
        anna.Leave(March31);

        Assert.Throws<EmployeeNotEmployedException>(() => anna.ReportTime(March31.AddDays(1), Nine, Noon));
    }

    [Fact]
    public void TimeCannotBeReportedBetweenTwoEmploymentPeriods()
    {
        var anna = JoinAnna();
        anna.Leave(March31);
        anna.Rejoin(May1, 18m);

        Assert.Throws<EmployeeNotEmployedException>(() => anna.ReportTime(new DateOnly(2026, 4, 15), Nine, Noon));
    }

    [Fact]
    public void TimeCanBeReportedInAnEarlierEmploymentPeriod()
    {
        var anna = JoinAnna();
        anna.Leave(March31);
        anna.Rejoin(May1, 18m);

        var entry = anna.ReportTime(new DateOnly(2026, 2, 10), Nine, Noon);

        Assert.Equal(new DateOnly(2026, 2, 10), entry.WorkDate);
    }

    [Theory]
    [InlineData(12, 0, 12, 0)]   // no duration
    [InlineData(12, 0, 9, 0)]    // ends before it starts
    public void ToTimeMustBeLaterThanFromTime(int fromHour, int fromMinute, int toHour, int toMinute)
    {
        var anna = JoinAnna();

        Assert.Throws<ArgumentException>(
            () => anna.ReportTime(Start, new TimeOnly(fromHour, fromMinute), new TimeOnly(toHour, toMinute)));
    }
}
