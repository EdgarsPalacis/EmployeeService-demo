using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;

namespace EmployeeService.Domain.Tests.Employees;

public class EmployeeTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);

    private static Employee JoinAnna(DateOnly? startDate = null, decimal hourlyRate = 15.50m) =>
        Employee.Join(
            personalCode: "010190-12345",
            firstName: "Anna",
            lastName: "Ozola",
            email: "anna@inbox.lv",
            startDate: startDate ?? Start,
            hourlyRate: hourlyRate);

    private static EmploymentPeriod LatestPeriod(Employee employee) =>
        employee.EmploymentPeriods.MaxBy(period => period.StartDate)!;

    // Join

    [Fact]
    public void JoinCreatesEmployeeWithTheGivenDetails()
    {
        var employee = JoinAnna();

        Assert.NotEqual(Guid.Empty, employee.Id);
        Assert.Equal("010190-12345", employee.PersonalCode.Value);
        Assert.Equal("Anna", employee.FirstName);
        Assert.Equal("Ozola", employee.LastName);
        Assert.Equal("anna@inbox.lv", employee.Email.Value);
    }

    [Fact]
    public void JoinCreatesOneOpenPeriodWithTheStartDateAndRate()
    {
        var employee = JoinAnna();

        var period = Assert.Single(employee.EmploymentPeriods);
        Assert.NotEqual(Guid.Empty, period.Id);
        Assert.Equal(Start, period.StartDate);
        Assert.Null(period.EndDate);
        Assert.True(period.IsOpen);

        var rate = Assert.Single(period.EffectiveRates);
        Assert.Equal(Start, rate.EffectiveFrom);
        Assert.Equal(new HourlyRate(15.50m), rate.Rate);
    }

    [Fact]
    public void EachEmployeeGetsItsOwnId()
    {
        Assert.NotEqual(JoinAnna().Id, JoinAnna().Id);
    }

    [Fact]
    public void JoinTrimsNames()
    {
        var employee = Employee.Join("010190-12345", "  Anna ", " Ozola  ", "anna@inbox.lv", Start, 15.50m);

        Assert.Equal("Anna", employee.FirstName);
        Assert.Equal("Ozola", employee.LastName);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void JoinRejectsEmptyFirstName(string firstName)
    {
        Assert.Throws<ArgumentException>(
            () => Employee.Join("010190-12345", firstName, "Ozola", "anna@inbox.lv", Start, 15.50m));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void JoinRejectsEmptyLastName(string lastName)
    {
        Assert.Throws<ArgumentException>(
            () => Employee.Join("010190-12345", "Anna", lastName, "anna@inbox.lv", Start, 15.50m));
    }

    [Fact]
    public void JoinRejectsMalformedPersonalCode()
    {
        Assert.Throws<ArgumentException>(
            () => Employee.Join("12345", "Anna", "Ozola", "anna@inbox.lv", Start, 15.50m));
    }

    [Fact]
    public void JoinRejectsMalformedEmail()
    {
        Assert.Throws<ArgumentException>(
            () => Employee.Join("010190-12345", "Anna", "Ozola", "not-an-email", Start, 15.50m));
    }

    [Fact]
    public void JoinRejectsRateOfZero()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => JoinAnna(hourlyRate: 0m));
    }

    // IsEmployedOn

    [Fact]
    public void EmployeeIsEmployedFromTheStartDateOnwards()
    {
        var employee = JoinAnna();

        Assert.False(employee.IsEmployedOn(Start.AddDays(-1)));
        Assert.True(employee.IsEmployedOn(Start));
        Assert.True(employee.IsEmployedOn(Start.AddYears(10)));
    }

    [Fact]
    public void EmployeeIsEmployedUpToAndIncludingTheEndDate()
    {
        var employee = JoinAnna();
        var endDate = Start.AddMonths(3);

        employee.Leave(endDate);

        Assert.True(employee.IsEmployedOn(endDate));
        Assert.False(employee.IsEmployedOn(endDate.AddDays(1)));
    }

    // Leave

    [Fact]
    public void LeaveSetsTheEndDateOnTheOpenPeriod()
    {
        var employee = JoinAnna();
        var endDate = Start.AddMonths(3);

        employee.Leave(endDate);

        var period = Assert.Single(employee.EmploymentPeriods);
        Assert.Equal(endDate, period.EndDate);
        Assert.False(period.IsOpen);
    }

    [Fact]
    public void LeaveOnTheStartDateIsAccepted()
    {
        var employee = JoinAnna();

        employee.Leave(Start);

        Assert.Equal(Start, LatestPeriod(employee).EndDate);
    }

    [Fact]
    public void LeaveBeforeTheStartDateIsRefused()
    {
        var employee = JoinAnna();

        Assert.Throws<InvalidEmploymentEndDateException>(() => employee.Leave(Start.AddDays(-1)));
    }

    [Fact]
    public void LeaveWithoutAnOpenPeriodIsRefused()
    {
        var employee = JoinAnna();
        employee.Leave(Start.AddMonths(3));

        Assert.Throws<EmployeeNotEmployedException>(() => employee.Leave(Start.AddMonths(4)));
    }

    [Fact]
    public void LeaveRemovesRatesScheduledAfterTheEndDate()
    {
        var employee = JoinAnna();
        employee.ChangeRate(Start.AddMonths(2), 18m);

        employee.Leave(Start.AddMonths(1));

        var rate = Assert.Single(LatestPeriod(employee).EffectiveRates);
        Assert.Equal(new HourlyRate(15.50m), rate.Rate);
    }

    [Fact]
    public void LeaveKeepsRatesThatStartedOnOrBeforeTheEndDate()
    {
        var employee = JoinAnna();
        var endDate = Start.AddMonths(2);
        employee.ChangeRate(endDate, 18m);

        employee.Leave(endDate);

        Assert.Equal(2, LatestPeriod(employee).EffectiveRates.Count);
    }

    // UndoLeave

    [Fact]
    public void UndoLeaveClearsTheEndDate()
    {
        var employee = JoinAnna();
        var endDate = Start.AddMonths(3);
        employee.Leave(endDate);

        employee.UndoLeave();

        var period = Assert.Single(employee.EmploymentPeriods);
        Assert.Null(period.EndDate);
        Assert.True(employee.IsEmployedOn(endDate.AddDays(1)));
    }

    [Fact]
    public void UndoLeaveIsRefusedWhenNoLeaveIsRegistered()
    {
        var employee = JoinAnna();

        Assert.Throws<LeaveCannotBeUndoneException>(() => employee.UndoLeave());
    }

    [Fact]
    public void UndoLeaveReopensTheLatestPeriodOnly()
    {
        var employee = JoinAnna();
        var firstEndDate = Start.AddMonths(3);
        employee.Leave(firstEndDate);
        var secondStartDate = firstEndDate.AddMonths(1);
        employee.Rejoin(secondStartDate, 16m);
        employee.Leave(secondStartDate.AddMonths(2));

        employee.UndoLeave();

        var first = employee.EmploymentPeriods.Single(period => period.StartDate == Start);
        var second = employee.EmploymentPeriods.Single(period => period.StartDate == secondStartDate);
        Assert.Equal(firstEndDate, first.EndDate);
        Assert.Null(second.EndDate);
    }

    [Fact]
    public void UndoLeaveDoesNotBringBackRatesRemovedByTheLeave()
    {
        var employee = JoinAnna();
        employee.ChangeRate(Start.AddMonths(2), 18m);
        employee.Leave(Start.AddMonths(1));

        employee.UndoLeave();

        Assert.Single(LatestPeriod(employee).EffectiveRates);
    }

    // Rejoin

    [Fact]
    public void RejoinAddsANewOpenPeriodWithTheStartDateAndRate()
    {
        var employee = JoinAnna();
        employee.Leave(Start.AddMonths(3));
        var secondStartDate = Start.AddMonths(6);

        employee.Rejoin(secondStartDate, 17m);

        Assert.Equal(2, employee.EmploymentPeriods.Count);
        var period = LatestPeriod(employee);
        Assert.Equal(secondStartDate, period.StartDate);
        Assert.True(period.IsOpen);
        var rate = Assert.Single(period.EffectiveRates);
        Assert.Equal(secondStartDate, rate.EffectiveFrom);
        Assert.Equal(new HourlyRate(17m), rate.Rate);
    }

    [Fact]
    public void RejoinKeepsTheEarlierPeriodUnchanged()
    {
        var employee = JoinAnna();
        var endDate = Start.AddMonths(3);
        employee.Leave(endDate);

        employee.Rejoin(endDate.AddMonths(1), 17m);

        var first = employee.EmploymentPeriods.Single(period => period.StartDate == Start);
        Assert.Equal(endDate, first.EndDate);
    }

    [Fact]
    public void RejoinWhileAPeriodIsOpenIsRefused()
    {
        var employee = JoinAnna();

        Assert.Throws<EmployeeAlreadyEmployedException>(() => employee.Rejoin(Start.AddMonths(6), 17m));
    }

    [Fact]
    public void RejoinIsRefusedWhileAPeriodThatHasNotStartedYetIsOpen()
    {
        var employee = JoinAnna(startDate: Start.AddYears(5));

        Assert.Throws<EmployeeAlreadyEmployedException>(() => employee.Rejoin(Start.AddYears(6), 17m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-30)]
    public void RejoinOnOrBeforeThePreviousEndDateIsRefused(int daysAfterPreviousEndDate)
    {
        var employee = JoinAnna();
        var endDate = Start.AddMonths(3);
        employee.Leave(endDate);

        Assert.Throws<EmploymentPeriodOverlapException>(
            () => employee.Rejoin(endDate.AddDays(daysAfterPreviousEndDate), 17m));
    }

    [Fact]
    public void RejoinOnTheDayAfterThePreviousEndDateIsAccepted()
    {
        var employee = JoinAnna();
        var endDate = Start.AddMonths(3);
        employee.Leave(endDate);

        employee.Rejoin(endDate.AddDays(1), 17m);

        Assert.Equal(endDate.AddDays(1), LatestPeriod(employee).StartDate);
    }

    // ChangeRate

    [Fact]
    public void ChangeRateAddsARateToTheOpenPeriod()
    {
        var employee = JoinAnna();
        var effectiveFrom = Start.AddMonths(2);

        employee.ChangeRate(effectiveFrom, 18m);

        var period = Assert.Single(employee.EmploymentPeriods);
        Assert.Equal(2, period.EffectiveRates.Count);
        Assert.Contains(period.EffectiveRates, rate => rate.EffectiveFrom == effectiveFrom && rate.Rate == new HourlyRate(18m));
    }

    [Fact]
    public void ChangeRateWithoutAnOpenPeriodIsRefused()
    {
        var employee = JoinAnna();
        employee.Leave(Start.AddMonths(3));

        Assert.Throws<EmployeeNotEmployedException>(() => employee.ChangeRate(Start.AddMonths(2), 18m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ChangeRateOnOrBeforeTheStartDateIsRefused(int daysAfterStart)
    {
        var employee = JoinAnna();

        Assert.Throws<InvalidRateEffectiveDateException>(() => employee.ChangeRate(Start.AddDays(daysAfterStart), 18m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ChangeRateOnOrBeforeTheLatestRateIsRefused(int daysAfterLatestRate)
    {
        var employee = JoinAnna();
        var latestRateDate = Start.AddMonths(2);
        employee.ChangeRate(latestRateDate, 18m);

        Assert.Throws<InvalidRateEffectiveDateException>(
            () => employee.ChangeRate(latestRateDate.AddDays(daysAfterLatestRate), 20m));
    }

    [Fact]
    public void ChangeRateRejectsRateOfZero()
    {
        var employee = JoinAnna();

        Assert.Throws<ArgumentOutOfRangeException>(() => employee.ChangeRate(Start.AddMonths(2), 0m));
    }

    // RateOn

    [Fact]
    public void RateOnIsNullBeforeTheStartDate()
    {
        var employee = JoinAnna();

        Assert.Null(employee.RateOn(Start.AddDays(-1)));
    }

    [Fact]
    public void RateOnFollowsTheRateHistory()
    {
        var employee = JoinAnna();
        var raiseDate = Start.AddMonths(2);
        employee.ChangeRate(raiseDate, 18m);

        Assert.Equal(new HourlyRate(15.50m), employee.RateOn(Start));
        Assert.Equal(new HourlyRate(15.50m), employee.RateOn(raiseDate.AddDays(-1)));
        Assert.Equal(new HourlyRate(18m), employee.RateOn(raiseDate));
        Assert.Equal(new HourlyRate(18m), employee.RateOn(raiseDate.AddYears(1)));
    }

    [Fact]
    public void RateOnIsNullAfterTheEndDate()
    {
        var employee = JoinAnna();
        var endDate = Start.AddMonths(3);
        employee.Leave(endDate);

        Assert.Equal(new HourlyRate(15.50m), employee.RateOn(endDate));
        Assert.Null(employee.RateOn(endDate.AddDays(1)));
    }

    [Fact]
    public void RateOnUsesTheRateOfThePeriodThatCoversTheDate()
    {
        var employee = JoinAnna();
        var firstEndDate = Start.AddMonths(3);
        employee.Leave(firstEndDate);
        var secondStartDate = firstEndDate.AddMonths(2);
        employee.Rejoin(secondStartDate, 17m);

        Assert.Equal(new HourlyRate(15.50m), employee.RateOn(firstEndDate));
        Assert.Null(employee.RateOn(firstEndDate.AddDays(1)));
        Assert.Equal(new HourlyRate(17m), employee.RateOn(secondStartDate));
    }

    // UpdateDetails

    [Fact]
    public void UpdateDetailsChangesNamesAndEmail()
    {
        var employee = JoinAnna();

        employee.UpdateDetails("Anna Marija", "Kalnina", "anna.kalnina@example.lv");

        Assert.Equal("Anna Marija", employee.FirstName);
        Assert.Equal("Kalnina", employee.LastName);
        Assert.Equal("anna.kalnina@example.lv", employee.Email.Value);
    }

    [Fact]
    public void UpdateDetailsTrimsNamesAndNormalisesEmail()
    {
        var employee = JoinAnna();

        employee.UpdateDetails("  Anna ", " Kalnina  ", " Anna.Kalnina@Example.LV ");

        Assert.Equal("Anna", employee.FirstName);
        Assert.Equal("Kalnina", employee.LastName);
        Assert.Equal("anna.kalnina@example.lv", employee.Email.Value);
    }

    [Fact]
    public void UpdateDetailsKeepsIdPersonalCodeAndPeriods()
    {
        var employee = JoinAnna();
        var id = employee.Id;

        employee.UpdateDetails("Anna", "Kalnina", "anna.kalnina@example.lv");

        Assert.Equal(id, employee.Id);
        Assert.Equal("010190-12345", employee.PersonalCode.Value);
        Assert.Single(employee.EmploymentPeriods);
    }

    [Theory]
    [InlineData("", "Kalnina", "anna.kalnina@example.lv")]
    [InlineData("Anna", "   ", "anna.kalnina@example.lv")]
    [InlineData("Anna", "Kalnina", "not-an-email")]
    public void UpdateDetailsRejectsInvalidInputAndChangesNothing(string firstName, string lastName, string email)
    {
        var employee = JoinAnna();

        Assert.Throws<ArgumentException>(() => employee.UpdateDetails(firstName, lastName, email));

        Assert.Equal("Anna", employee.FirstName);
        Assert.Equal("Ozola", employee.LastName);
        Assert.Equal("anna@example.lv", employee.Email.Value);
    }
}
