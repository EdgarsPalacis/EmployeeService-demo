using EmployeeService.Domain.SalaryCalculations;

namespace EmployeeService.Domain.Tests.Salary;

public class YearMonthTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    [InlineData(-1)]
    public void MonthMustBeBetweenOneAndTwelve(int month)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new YearMonth(2026, month));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(10000)]
    public void YearMustBeBetweenOneAnd9999(int year)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new YearMonth(year, 1));
    }

    [Theory]
    [InlineData(2026, 11, 30)]
    [InlineData(2026, 12, 31)]
    [InlineData(2026, 2, 28)]
    [InlineData(2024, 2, 29)]
    public void FirstAndLastDayFollowTheCalendar(int year, int month, int lastDay)
    {
        var yearMonth = new YearMonth(year, month);

        Assert.Equal(new DateOnly(year, month, 1), yearMonth.FirstDay);
        Assert.Equal(new DateOnly(year, month, lastDay), yearMonth.LastDay);
    }

    [Fact]
    public void MonthContainsItsOwnDaysOnly()
    {
        var november = new YearMonth(2026, 11);

        Assert.True(november.Contains(new DateOnly(2026, 11, 1)));
        Assert.True(november.Contains(new DateOnly(2026, 11, 30)));
        Assert.False(november.Contains(new DateOnly(2026, 10, 31)));
        Assert.False(november.Contains(new DateOnly(2026, 12, 1)));
        Assert.False(november.Contains(new DateOnly(2025, 11, 15)));
    }

    [Fact]
    public void MonthHasEndedOnlyFromTheFirstDayOfTheNextMonth()
    {
        var october = new YearMonth(2026, 10);

        Assert.False(october.HasEndedBy(new DateOnly(2026, 10, 15)));
        Assert.False(october.HasEndedBy(new DateOnly(2026, 10, 31)));
        Assert.True(october.HasEndedBy(new DateOnly(2026, 11, 1)));
    }

    [Fact]
    public void MonthOfADateIsThatDatesMonth()
    {
        Assert.Equal(new YearMonth(2026, 11), YearMonth.Of(new DateOnly(2026, 11, 26)));
    }

    [Fact]
    public void TextFormIsYearHyphenTwoDigitMonth()
    {
        Assert.Equal("2026-03", new YearMonth(2026, 3).ToString());
    }
}
