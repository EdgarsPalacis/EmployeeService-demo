using EmployeeService.Domain.Employees;

namespace EmployeeService.Domain.Tests.Employees;

public class PersonalCodeTests
{
    [Theory]
    [InlineData("01019012345")]
    [InlineData("010190-12345")]
    [InlineData("  010190-12345  ")]
    public void CodeIsStoredAsSixDigitsHyphenFiveDigits(string value)
    {
        Assert.Equal("010190-12345", new PersonalCode(value).Value);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("0101901234")]
    [InlineData("010190123456")]
    [InlineData("01019-012345")]
    [InlineData("010190--2345")]
    [InlineData("010190 12345")]
    [InlineData("010190-1234a")]
    [InlineData("abcdefghijk")]
    public void MalformedCodeIsRejected(string value)
    {
        Assert.Throws<ArgumentException>(() => new PersonalCode(value));
    }

    [Fact]
    public void NullIsRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new PersonalCode(null!));
    }

    [Fact]
    public void CodesWithAndWithoutHyphenAreEqual()
    {
        Assert.Equal(new PersonalCode("010190-12345"), new PersonalCode("01019012345"));
    }

    [Fact]
    public void ErrorMessageDoesNotContainTheCode()
    {
        var exception = Assert.Throws<ArgumentException>(() => new PersonalCode("010190-1234a"));

        Assert.DoesNotContain("010190", exception.Message);
    }
}
