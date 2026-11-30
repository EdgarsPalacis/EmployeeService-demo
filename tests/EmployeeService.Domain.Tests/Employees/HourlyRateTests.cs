using EmployeeService.Domain.Employees;

namespace EmployeeService.Domain.Tests.Employees;

public class HourlyRateTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void RateMustBeGreaterThanZero(decimal value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new HourlyRate(value));
    }

    [Fact]
    public void RatesWithTheSameValueAreEqual()
    {
        Assert.Equal(new HourlyRate(15.5m), new HourlyRate(15.5m));
    }
}