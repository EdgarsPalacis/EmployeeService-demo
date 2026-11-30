using System.Globalization;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;
using EmployeeService.Domain.Salary;
using EmployeeService.Domain.Salary.Exceptions;
using EmployeeService.Domain.Tests.Salary;
using EmployeeService.Domain.TimeEntries;
using EmployeeService.Domain.TimeEntries.Exceptions;

namespace EmployeeService.Domain.Tests.TimeEntries;

public class TimeReportServiceTests
{
    private const int TwelveHours = 12 * 60;

    // Anna joined on 1 January 2026. Today is Monday 15 June 2026.
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly LastFriday = new(2026, 6, 12);
    private static readonly DateOnly Today = new(2026, 6, 15);
    private static readonly DateOnly Tomorrow = new(2026, 6, 16);

    private readonly FakeTimeEntryRepository _repository = new();
    private readonly FakeSalaryCalculationRepository _salaryCalculations = new();
    private readonly TimeReportService _service;
    private readonly Employee _anna = Employee.Join("010190-12345", "Anna", "Ozola", "anna@inbox.lv", Start, 15.50m);

    public TimeReportServiceTests()
    {
        _service = new TimeReportService(_repository, _salaryCalculations);
    }

    private static TimeOnly At(string time) => TimeOnly.ParseExact(time, "HH:mm", CultureInfo.InvariantCulture);

    private Task<TimeEntry> ReportTime(Employee employee, DateOnly workDate, string from, string to, int maxMinutesPerDay = TwelveHours) =>
        _service.ReportTimeAsync(employee, workDate, At(from), At(to), Today, maxMinutesPerDay, CancellationToken.None);

    private Task UpdateTime(TimeEntry entry, DateOnly workDate, string from, string to, int maxMinutesPerDay = TwelveHours) =>
        _service.UpdateTimeAsync(_anna, entry, workDate, At(from), At(to), Today, maxMinutesPerDay, CancellationToken.None);

    // Reporting

    [Fact]
    public async Task ReportTimeReturnsTheNewEntry()
    {
        var entry = await ReportTime(_anna, LastFriday, "09:00", "12:30");

        Assert.NotEqual(Guid.Empty, entry.Id);
        Assert.Equal(_anna.Id, entry.EmployeeId);
        Assert.Equal(LastFriday, entry.WorkDate);
        Assert.Equal(new TimeRange(At("09:00"), At("12:30")), entry.TimeRange);
        Assert.Equal(210, entry.Minutes);
    }

    [Fact]
    public async Task ReportTimeAddsTheEntryToTheRepository()
    {
        var entry = await ReportTime(_anna, LastFriday, "09:00", "12:00");

        Assert.Same(entry, Assert.Single(_repository.Entries));
    }

    [Fact]
    public async Task ReportTimeLeavesSavingToTheCaller()
    {
        await ReportTime(_anna, LastFriday, "09:00", "12:00");

        Assert.Equal(0, _repository.SaveCount);
    }

    // Future dates

    [Fact]
    public async Task TimeCanBeReportedForToday()
    {
        var entry = await ReportTime(_anna, Today, "09:00", "12:00");

        Assert.Equal(Today, entry.WorkDate);
    }

    [Fact]
    public async Task TimeCannotBeReportedForAFutureDate()
    {
        await Assert.ThrowsAsync<TimeEntryInFutureException>(() => ReportTime(_anna, Tomorrow, "09:00", "12:00"));

        Assert.Empty(_repository.Entries);
    }

    // Employment

    [Fact]
    public async Task TimeCannotBeReportedForADayTheEmployeeIsNotEmployed()
    {
        await Assert.ThrowsAsync<EmployeeNotEmployedException>(() => ReportTime(_anna, Start.AddDays(-1), "09:00", "12:00"));

        Assert.Empty(_repository.Entries);
    }

    // Overlap

    [Theory]
    [InlineData("10:00", "11:00")]   // inside
    [InlineData("08:00", "13:00")]   // around
    [InlineData("08:00", "09:01")]   // overlaps the start
    [InlineData("11:59", "13:00")]   // overlaps the end
    [InlineData("09:00", "12:00")]   // identical
    public async Task EntryOverlappingAnotherEntryOfTheSameDayIsRefused(string from, string to)
    {
        await ReportTime(_anna, LastFriday, "09:00", "12:00");

        await Assert.ThrowsAsync<TimeEntryOverlapException>(() => ReportTime(_anna, LastFriday, from, to));

        Assert.Single(_repository.Entries);
    }

    [Fact]
    public async Task EntryCanEndOrStartAtTheSameMinuteAsAnotherEntry()
    {
        await ReportTime(_anna, LastFriday, "09:00", "12:00");

        await ReportTime(_anna, LastFriday, "08:00", "09:00");   // ends at 09:00, when the existing entry starts
        await ReportTime(_anna, LastFriday, "12:00", "13:00");   // starts at 12:00, when the existing entry ends

        Assert.Equal(3, _repository.Entries.Count);
    }

    [Fact]
    public async Task SameTimesOnAnotherDayDoNotOverlap()
    {
        await ReportTime(_anna, LastFriday, "09:00", "12:00");

        await ReportTime(_anna, Today, "09:00", "12:00");

        Assert.Equal(2, _repository.Entries.Count);
    }

    [Fact]
    public async Task SameTimesOfAnotherEmployeeDoNotOverlap()
    {
        var janis = Employee.Join("020292-54321", "Janis", "Berzins", "janis@inbox.lv", Start, 14m);
        await ReportTime(_anna, LastFriday, "09:00", "12:00");

        await ReportTime(janis, LastFriday, "09:00", "12:00");

        Assert.Equal(2, _repository.Entries.Count);
    }

    // Daily limit

    [Fact]
    public async Task DayTotalCanReachTheDailyLimit()
    {
        await ReportTime(_anna, LastFriday, "08:00", "12:00");

        await ReportTime(_anna, LastFriday, "12:00", "20:00");

        Assert.Equal(TwelveHours, _repository.Entries.Sum(entry => entry.Minutes));
    }

    [Fact]
    public async Task DayTotalCannotExceedTheDailyLimit()
    {
        await ReportTime(_anna, LastFriday, "08:00", "12:00");
        await ReportTime(_anna, LastFriday, "12:00", "20:00");

        await Assert.ThrowsAsync<DailyLimitExceededException>(() => ReportTime(_anna, LastFriday, "20:00", "20:01"));

        Assert.Equal(2, _repository.Entries.Count);
    }

    [Fact]
    public async Task SingleEntryLongerThanTheDailyLimitIsRefused()
    {
        await Assert.ThrowsAsync<DailyLimitExceededException>(
            () => ReportTime(_anna, LastFriday, "09:00", "10:01", maxMinutesPerDay: 60));

        Assert.Empty(_repository.Entries);
    }

    [Fact]
    public async Task DailyLimitCountsEachDaySeparately()
    {
        await ReportTime(_anna, LastFriday, "08:00", "20:00");

        await ReportTime(_anna, Today, "08:00", "20:00");

        Assert.Equal(2, _repository.Entries.Count);
    }

    // Updating

    [Fact]
    public async Task UpdateTimeChangesTheDayAndTheTimes()
    {
        var entry = await ReportTime(_anna, LastFriday, "09:00", "12:00");

        await UpdateTime(entry, Today, "13:00", "17:30");

        Assert.Equal(Today, entry.WorkDate);
        Assert.Equal(new TimeRange(At("13:00"), At("17:30")), entry.TimeRange);
        Assert.Equal(270, entry.Minutes);
    }

    [Fact]
    public async Task UpdateTimeKeepsTheIdAndTheEmployee()
    {
        var entry = await ReportTime(_anna, LastFriday, "09:00", "12:00");
        var id = entry.Id;

        await UpdateTime(entry, LastFriday, "10:00", "12:00");

        Assert.Equal(id, entry.Id);
        Assert.Equal(_anna.Id, entry.EmployeeId);
    }

    [Fact]
    public async Task UpdatedEntryDoesNotOverlapItself()
    {
        var entry = await ReportTime(_anna, LastFriday, "09:00", "12:00");

        await UpdateTime(entry, LastFriday, "10:00", "13:00");

        Assert.Equal(new TimeRange(At("10:00"), At("13:00")), entry.TimeRange);
    }

    [Fact]
    public async Task UpdatedEntryCannotOverlapAnotherEntryOfTheDay()
    {
        await ReportTime(_anna, LastFriday, "09:00", "12:00");
        var afternoon = await ReportTime(_anna, LastFriday, "13:00", "17:00");

        await Assert.ThrowsAsync<TimeEntryOverlapException>(() => UpdateTime(afternoon, LastFriday, "11:00", "17:00"));

        Assert.Equal(new TimeRange(At("13:00"), At("17:00")), afternoon.TimeRange);
    }

    [Fact]
    public async Task UpdatedEntryIsNotCountedTwiceAgainstTheDailyLimit()
    {
        var entry = await ReportTime(_anna, LastFriday, "08:00", "20:00");

        await UpdateTime(entry, LastFriday, "09:00", "21:00");

        Assert.Equal(TwelveHours, entry.Minutes);
    }

    [Fact]
    public async Task UpdatedEntryCannotExceedTheDailyLimit()
    {
        await ReportTime(_anna, LastFriday, "08:00", "12:00");
        var afternoon = await ReportTime(_anna, LastFriday, "12:00", "20:00");

        await Assert.ThrowsAsync<DailyLimitExceededException>(() => UpdateTime(afternoon, LastFriday, "12:00", "20:01"));

        Assert.Equal(new TimeRange(At("12:00"), At("20:00")), afternoon.TimeRange);
    }

    [Fact]
    public async Task EntryCannotBeMovedToAFutureDate()
    {
        var entry = await ReportTime(_anna, LastFriday, "09:00", "12:00");

        await Assert.ThrowsAsync<TimeEntryInFutureException>(() => UpdateTime(entry, Tomorrow, "09:00", "12:00"));

        Assert.Equal(LastFriday, entry.WorkDate);
    }

    [Fact]
    public async Task EntryCannotBeMovedToADayTheEmployeeIsNotEmployed()
    {
        var entry = await ReportTime(_anna, LastFriday, "09:00", "12:00");

        await Assert.ThrowsAsync<EmployeeNotEmployedException>(() => UpdateTime(entry, Start.AddDays(-1), "09:00", "12:00"));

        Assert.Equal(LastFriday, entry.WorkDate);
    }

    [Fact]
    public async Task UpdateTimeRejectsToTimeNotLaterThanFromTime()
    {
        var entry = await ReportTime(_anna, LastFriday, "09:00", "12:00");

        await Assert.ThrowsAsync<ArgumentException>(() => UpdateTime(entry, LastFriday, "12:00", "09:00"));

        Assert.Equal(new TimeRange(At("09:00"), At("12:00")), entry.TimeRange);
    }

    [Fact]
    public async Task UpdateTimeRejectsAnEntryOfAnotherEmployee()
    {
        var janis = Employee.Join("020292-54321", "Janis", "Berzins", "janis@inbox.lv", Start, 14m);
        var janisEntry = await ReportTime(janis, LastFriday, "09:00", "12:00");

        await Assert.ThrowsAsync<ArgumentException>(() => UpdateTime(janisEntry, LastFriday, "10:00", "12:00"));
    }

    // Deleting

    [Fact]
    public async Task DeleteTimeRemovesTheEntryFromTheRepository()
    {
        var morning = await ReportTime(_anna, LastFriday, "09:00", "12:00");
        var afternoon = await ReportTime(_anna, LastFriday, "13:00", "17:00");

        await _service.DeleteTimeAsync(morning, CancellationToken.None);

        Assert.Same(afternoon, Assert.Single(_repository.Entries));
    }

    [Fact]
    public async Task TimeOfADeletedEntryCanBeReportedAgain()
    {
        var entry = await ReportTime(_anna, LastFriday, "09:00", "12:00");
        await _service.DeleteTimeAsync(entry, CancellationToken.None);

        await ReportTime(_anna, LastFriday, "09:00", "12:00");

        Assert.Single(_repository.Entries);
    }

    // Month lock. May 2026 is finalized in these tests; today is 15 June.

    private static readonly YearMonth May = new(2026, 5);
    private static readonly DateOnly May4 = new(2026, 5, 4);
    private static readonly DateOnly April30 = new(2026, 4, 30);
    private static readonly DateOnly June1 = new(2026, 6, 1);

    [Fact]
    public async Task TimeCannotBeReportedInAFinalizedMonth()
    {
        _salaryCalculations.Finalize(May);

        await Assert.ThrowsAsync<MonthFinalizedException>(() => ReportTime(_anna, May4, "09:00", "12:00"));

        Assert.Empty(_repository.Entries);
    }

    [Theory]
    [InlineData(2026, 4, 30)]   // the day before the finalized month
    [InlineData(2026, 6, 1)]    // the day after it
    public async Task TimeCanBeReportedOutsideTheFinalizedMonth(int year, int month, int day)
    {
        _salaryCalculations.Finalize(May);

        await ReportTime(_anna, new DateOnly(year, month, day), "09:00", "12:00");

        Assert.Single(_repository.Entries);
    }

    [Fact]
    public async Task EntryInAFinalizedMonthCannotBeUpdated()
    {
        var entry = await ReportTime(_anna, May4, "09:00", "12:00");
        _salaryCalculations.Finalize(May);

        await Assert.ThrowsAsync<MonthFinalizedException>(() => UpdateTime(entry, May4, "09:00", "13:00"));

        Assert.Equal(new TimeRange(At("09:00"), At("12:00")), entry.TimeRange);
    }

    [Fact]
    public async Task EntryCannotBeMovedOutOfAFinalizedMonth()
    {
        var entry = await ReportTime(_anna, May4, "09:00", "12:00");
        _salaryCalculations.Finalize(May);

        await Assert.ThrowsAsync<MonthFinalizedException>(() => UpdateTime(entry, June1, "09:00", "12:00"));

        Assert.Equal(May4, entry.WorkDate);
    }

    [Fact]
    public async Task EntryCannotBeMovedIntoAFinalizedMonth()
    {
        var entry = await ReportTime(_anna, April30, "09:00", "12:00");
        _salaryCalculations.Finalize(May);

        await Assert.ThrowsAsync<MonthFinalizedException>(() => UpdateTime(entry, May4, "09:00", "12:00"));

        Assert.Equal(April30, entry.WorkDate);
    }

    [Fact]
    public async Task EntryInAFinalizedMonthCannotBeDeleted()
    {
        var entry = await ReportTime(_anna, May4, "09:00", "12:00");
        _salaryCalculations.Finalize(May);

        await Assert.ThrowsAsync<MonthFinalizedException>(() => _service.DeleteTimeAsync(entry, CancellationToken.None));

        Assert.Single(_repository.Entries);
    }

    [Fact]
    public async Task RevokingTheCalculationOpensTheMonthAgain()
    {
        var calculation = _salaryCalculations.Finalize(May);
        calculation.Revoke(DateTimeOffset.UnixEpoch);

        await ReportTime(_anna, May4, "09:00", "12:00");

        Assert.Single(_repository.Entries);
    }
}
