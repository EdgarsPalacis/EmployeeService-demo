using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;
using EmployeeService.Domain.Salary;
using EmployeeService.Domain.Tests.Salary;
using EmployeeService.Domain.Tests.TimeEntries;

namespace EmployeeService.Domain.Tests.Employees;

public class EmploymentServiceTests
{
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly March10 = new(2026, 3, 10);
    private static readonly DateOnly March31 = new(2026, 3, 31);

    private static readonly TimeOnly Nine = new(9, 0);
    private static readonly TimeOnly Noon = new(12, 0);

    private readonly FakeTimeEntryRepository _timeEntries = new();
    private readonly FakeSalaryCalculationRepository _salaryCalculations = new();
    private readonly EmploymentService _service;
    private readonly Employee _anna = Employee.Join("010190-12345", "Anna", "Ozola", "anna@inbox.lv", Start, 15.50m);

    public EmploymentServiceTests()
    {
        _service = new EmploymentService(_timeEntries, _salaryCalculations);
    }

    private void AnnaReportedTimeOn(DateOnly workDate) => _timeEntries.Add(_anna.ReportTime(workDate, Nine, Noon));

    // The same two steps the application service takes: the check, then the change.
    private async Task Leave(DateOnly endDate)
    {
        await _service.EnsureLeaveIsAllowedAsync(_anna, endDate, CancellationToken.None);
        _anna.Leave(endDate);
    }

    [Fact]
    public async Task EmployeeWithoutTimeEntriesCanLeave()
    {
        await Leave(March31);

        Assert.False(_anna.IsEmployedOn(March31.AddDays(1)));
        Assert.Equal(March31, Assert.Single(_anna.EmploymentPeriods).EndDate);
    }

    [Fact]
    public async Task EmployeeCanLeaveOnTheLastDayTimeWasReportedFor()
    {
        AnnaReportedTimeOn(March10);

        await Leave(March10);

        Assert.Equal(March10, Assert.Single(_anna.EmploymentPeriods).EndDate);
    }

    [Fact]
    public async Task EmployeeCanLeaveAfterTheLastDayTimeWasReportedFor()
    {
        AnnaReportedTimeOn(March10);

        await Leave(March31);

        Assert.Equal(March31, Assert.Single(_anna.EmploymentPeriods).EndDate);
    }

    [Fact]
    public async Task EmployeeCannotLeaveBeforeTheLastDayTimeWasReportedFor()
    {
        AnnaReportedTimeOn(new DateOnly(2026, 2, 5));
        AnnaReportedTimeOn(March10);

        await Assert.ThrowsAsync<InvalidEmploymentEndDateException>(() => Leave(March10.AddDays(-1)));

        Assert.Null(Assert.Single(_anna.EmploymentPeriods).EndDate);
    }

    [Fact]
    public async Task TimeEntriesOfAnotherEmployeeDoNotRestrictTheLeave()
    {
        var janis = Employee.Join("020292-54321", "Janis", "Berzins", "janis@inbox.lv", Start, 14m);
        _timeEntries.Add(janis.ReportTime(March31, Nine, Noon));

        await Leave(March10);

        Assert.Equal(March10, Assert.Single(_anna.EmploymentPeriods).EndDate);
    }

    [Fact]
    public async Task LeaveIsStillRefusedBeforeTheStartDate()
    {
        await Assert.ThrowsAsync<InvalidEmploymentEndDateException>(() => Leave(Start.AddDays(-1)));
    }

    [Fact]
    public async Task EmployeeWhoHasLeftCannotLeaveAgain()
    {
        AnnaReportedTimeOn(March10);
        await Leave(March31);

        await Assert.ThrowsAsync<EmployeeNotEmployedException>(() => Leave(March10.AddDays(-1)));
    }

    // Rate changes and finalized salary

    private Task EnsureRateChangeIsAllowed(DateOnly effectiveFrom) =>
        _service.EnsureRateChangeIsAllowedAsync(effectiveFrom, CancellationToken.None);

    [Fact]
    public async Task RateCanChangeOnAnyDateWhenNoMonthIsFinalized()
    {
        await EnsureRateChangeIsAllowed(March10);
    }

    [Theory]
    [InlineData(2026, 3, 1)]    // the first day of the finalized month
    [InlineData(2026, 3, 31)]   // its last day
    [InlineData(2026, 2, 15)]   // an earlier month: the rate would still apply in the finalized one
    public async Task RateCannotTakeEffectOnOrBeforeTheLastFinalizedDay(int year, int month, int day)
    {
        _salaryCalculations.Finalize(new YearMonth(2026, 3));

        await Assert.ThrowsAsync<InvalidRateEffectiveDateException>(
            () => EnsureRateChangeIsAllowed(new DateOnly(year, month, day)));
    }

    [Fact]
    public async Task RateCanTakeEffectOnTheDayAfterTheLastFinalizedDay()
    {
        _salaryCalculations.Finalize(new YearMonth(2026, 3));

        await EnsureRateChangeIsAllowed(new DateOnly(2026, 4, 1));
    }

    [Fact]
    public async Task TheLatestFinalizedMonthDecides()
    {
        _salaryCalculations.Finalize(new YearMonth(2026, 2));
        _salaryCalculations.Finalize(new YearMonth(2026, 3));

        await Assert.ThrowsAsync<InvalidRateEffectiveDateException>(() => EnsureRateChangeIsAllowed(March10));
    }

    [Fact]
    public async Task RevokedCalculationDoesNotRestrictRateChanges()
    {
        var calculation = _salaryCalculations.Finalize(new YearMonth(2026, 3));
        calculation.Revoke(DateTimeOffset.UnixEpoch);

        await EnsureRateChangeIsAllowed(March10);
    }
}
