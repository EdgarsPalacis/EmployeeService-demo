using System.Globalization;
using EmployeeService.Domain.SalaryCalculations;

namespace EmployeeService.Domain.Tests.Salary;

public class MoneyTests
{
    [Theory]
    [InlineData("1.004", "1.00")]
    [InlineData("1.005", "1.01")]
    [InlineData("1.015", "1.02")]
    [InlineData("2.5", "2.50")]
    [InlineData("0", "0.00")]
    public void AmountIsRoundedToTwoPlacesHalfAwayFromZero(string input, string expected)
    {
        var money = new Money(decimal.Parse(input, CultureInfo.InvariantCulture));

        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), money.Amount);
    }

    [Fact]
    public void NegativeAmountIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(-0.01m));
    }

    [Fact]
    public void AmountsAreAdded()
    {
        var money1 = new Money(10.5m);
        var money2 = new Money(5.25m);
        Assert.Equal(new Money(15.75m), money1 + money2);
    }

    [Fact]
    public void ZeroIsAnAmountOfZero()
    {
        Assert.Equal(0m, Money.Zero.Amount);
    }

    [Fact]
    public void AmountsWithTheSameValueAreEqual()
    {
        Assert.Equal(new Money(1.5m), new Money(1.50m));
    }

    [Fact]
    public void TextFormUsesTwoDecimalPlacesAndADot()
    {
        Assert.Equal("1234.50", new Money(1234.5m).ToString());
    }
}
