using EmployeeService.Domain.Employees;

namespace EmployeeService.Domain.Tests.Employees;

public class EmailTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("joe.example.lv")]
    [InlineData("joe@example@lv")]
    [InlineData("@example.lv")]
    [InlineData("joe@")]
    [InlineData("joe smith@example.lv")]
    public void MalformedAddressIsRejected(string value)
    {
        Assert.Throws<ArgumentException>(() => new Email(value));
    }

    [Fact]
    public void NullIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new Email(null!));
    }

    [Fact]
    public void AddressOfMaximumLengthIsAccepted()
    {
        var value = new string('a', Email.MaxLength - "@example.lv".Length) + "@example.lv";

        Assert.Equal(Email.MaxLength, new Email(value).Value.Length);
    }

    [Fact]
    public void AddressLongerThanMaximumLengthIsRejected()
    {
        var value = new string('a', Email.MaxLength - "@example.lv".Length + 1) + "@example.lv";

        Assert.Throws<ArgumentException>(() => new Email(value));
    }

    [Fact]
    public void LeadingAndTrailingSpacesAreRemoved()
    {
        Assert.Equal("joe@example.lv", new Email("  joe@example.lv  ").Value);
    }

    [Fact]
    public void AddressIsStoredInLowerCase()
    {
        Assert.Equal("joe@example.lv", new Email("Joe@Example.LV").Value);
    }

    [Fact]
    public void AddressesDifferingOnlyInLetterCaseAreEqual()
    {
        Assert.Equal(new Email("joe@example.lv"), new Email("JOE@EXAMPLE.LV"));
    }
}
