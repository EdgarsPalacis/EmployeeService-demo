using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Employees.Exceptions;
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
    private readonly EmploymentService _service;
    private readonly Employee _anna = Employee.Join("010190-12345", "Anna", "Ozola", "anna@inbox.lv", Start, 15.50m);

    public EmploymentServiceTests()
    {
        _service = new EmploymentService(_timeEntries);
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
}
