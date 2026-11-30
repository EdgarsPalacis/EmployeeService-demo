using EmployeeService.Domain.TimeEntries;
using EmployeeService.Domain.TimeEntries.Exceptions;

namespace EmployeeService.Domain.Tests.TimeEntries;

public class TimeRangeTests
{
    private static TimeRange Range(int fromHour, int fromMinute, int toHour, int toMinute) =>
        new(new TimeOnly(fromHour, fromMinute), new TimeOnly(toHour, toMinute));

    [Theory]
    [InlineData(9, 0, 9, 0)]
    [InlineData(9, 0, 8, 59)]
    [InlineData(23, 0, 0, 0)]
    public void ToTimeMustBeLaterThanFromTime(int fromHour, int fromMinute, int toHour, int toMinute)
    {
        Assert.Throws<InvalidTimeRangeException>(() => Range(fromHour, fromMinute, toHour, toMinute));
    }

    [Fact]
    public void FromTimeMustBeAWholeMinute()
    {
        Assert.Throws<ArgumentException>(() => new TimeRange(new TimeOnly(9, 0, 30), new TimeOnly(10, 0)));
    }

    [Fact]
    public void ToTimeMustBeAWholeMinute()
    {
        Assert.Throws<ArgumentException>(() => new TimeRange(new TimeOnly(9, 0), new TimeOnly(10, 0, 1)));
    }

    [Theory]
    [InlineData(9, 0, 9, 1, 1)]
    [InlineData(9, 0, 12, 30, 210)]
    [InlineData(0, 0, 23, 59, 1439)]
    public void DurationIsCountedInMinutes(int fromHour, int fromMinute, int toHour, int toMinute, int expectedMinutes)
    {
        Assert.Equal(expectedMinutes, Range(fromHour, fromMinute, toHour, toMinute).Minutes);
    }

    [Theory]
    [InlineData(10, 0, 11, 0)]   // inside
    [InlineData(8, 0, 13, 0)]    // around
    [InlineData(8, 0, 9, 1)]     // overlaps the start
    [InlineData(11, 59, 13, 0)]  // overlaps the end
    [InlineData(9, 0, 12, 0)]    // identical
    public void RangesSharingAnyTimeOverlap(int fromHour, int fromMinute, int toHour, int toMinute)
    {
        var morning = Range(9, 0, 12, 0);
        var other = Range(fromHour, fromMinute, toHour, toMinute);

        Assert.True(morning.Overlaps(other));
        Assert.True(other.Overlaps(morning));
    }

    [Theory]
    [InlineData(7, 0, 9, 0)]     // ends when the other starts
    [InlineData(12, 0, 13, 0)]   // starts when the other ends
    [InlineData(6, 0, 7, 0)]     // well before
    [InlineData(14, 0, 15, 0)]   // well after
    public void RangesThatOnlyTouchOrAreApartDoNotOverlap(int fromHour, int fromMinute, int toHour, int toMinute)
    {
        var morning = Range(9, 0, 12, 0);
        var other = Range(fromHour, fromMinute, toHour, toMinute);

        Assert.False(morning.Overlaps(other));
        Assert.False(other.Overlaps(morning));
    }

    [Fact]
    public void RangesWithTheSameTimesAreEqual()
    {
        Assert.Equal(Range(9, 0, 12, 0), Range(9, 0, 12, 0));
    }

    [Fact]
    public void TextFormShowsBothTimes()
    {
        Assert.Equal("09:00 to 12:30", Range(9, 0, 12, 30).ToString());
    }
}
