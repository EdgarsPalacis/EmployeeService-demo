using System.Net;
using System.Net.Http.Json;
using EmployeeService.Api.Common;
using EmployeeService.Api.Employees;
using EmployeeService.Api.Salary;
using EmployeeService.Api.Tests.Support;
using EmployeeService.Api.TimeEntries;

namespace EmployeeService.Api.Tests.Salary;

public sealed class SalaryCalculationsApiTests : ApiTestBase
{
    private const string SalaryCalculationsUrl = "api/v1/salary-calculations";

    // Today is 15 June 2026 (see ApiFactory), so May is the latest month that has ended.
    private static readonly DateOnly Start = new(2026, 1, 1);

    // Calculate

    [Fact]
    public async Task CalculateSalaryReturns201WithLinesAndTotal()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        var janis = await CreateEmployee("020292-54321", "janis@inbox.lv", hourlyRate: 14m);
        await ReportTime(anna.Id, May(4), At(9), At(12));    // 3 hours
        await ReportTime(anna.Id, May(5), At(9), At(17));    // 8 hours
        await ReportTime(janis.Id, May(4), At(9), At(11));   // 2 hours

        var response = await SendCalculate(2026, 5);

        var calculation = await Read<SalaryCalculationResource>(response, HttpStatusCode.Created);
        Assert.NotEqual(Guid.Empty, calculation.Id);
        Assert.Equal(2026, calculation.Year);
        Assert.Equal(5, calculation.Month);
        Assert.Equal("Finalized", calculation.Status);
        Assert.Null(calculation.RevokedAt);
        Assert.Equal(198.50m, calculation.Total);
        Assert.Equal(2, calculation.Lines.Count);

        var annasLine = Assert.Single(calculation.Lines, line => line.EmployeeId == anna.Id);
        Assert.Equal(anna.CurrentEmployment!.Id, annasLine.EmploymentPeriodId);
        Assert.Equal(15.50m, annasLine.HourlyRate);
        Assert.Equal(May(4), annasLine.FirstWorkDate);
        Assert.Equal(May(5), annasLine.LastWorkDate);
        Assert.Equal(660, annasLine.Minutes);
        Assert.Equal(170.50m, annasLine.Amount);

        var janisLine = Assert.Single(calculation.Lines, line => line.EmployeeId == janis.Id);
        Assert.Equal(120, janisLine.Minutes);
        Assert.Equal(28m, janisLine.Amount);
    }

    [Fact]
    public async Task CalculateSalaryReturnsLocationOfTheNewCalculation()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await ReportTime(anna.Id, May(4), At(9), At(12));

        var response = await SendCalculate(2026, 5);
        var created = await Read<SalaryCalculationResource>(response, HttpStatusCode.Created);

        Assert.NotNull(response.Headers.Location);
        Assert.Equal($"/{SalaryCalculationsUrl}/{created.Id}", response.Headers.Location.AbsolutePath);

        var fetched = await Read<SalaryCalculationResource>(await Client.GetAsync(response.Headers.Location));
        Assert.Equal(created.Id, fetched.Id);
        Assert.Equal(created.Status, fetched.Status);
        Assert.Equal(created.FinalizedAt, fetched.FinalizedAt);
        Assert.Equal(created.Total, fetched.Total);
        Assert.Equal(created.Lines, fetched.Lines);
    }

    [Fact]
    public async Task CalculateSalaryIgnoresTimeEntriesOfOtherMonths()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await ReportTime(anna.Id, new DateOnly(2026, 4, 30), At(9), At(17));
        await ReportTime(anna.Id, May(4), At(9), At(10));
        await ReportTime(anna.Id, new DateOnly(2026, 6, 1), At(9), At(17));

        var response = await SendCalculate(2026, 5);

        var calculation = await Read<SalaryCalculationResource>(response, HttpStatusCode.Created);
        Assert.Equal(60, Assert.Single(calculation.Lines).Minutes);
        Assert.Equal(15.50m, calculation.Total);
    }

    [Fact]
    public async Task CalculateSalaryForMonthWithoutTimeEntriesReturnsCalculationWithoutLines()
    {
        var response = await SendCalculate(2026, 5);

        var calculation = await Read<SalaryCalculationResource>(response, HttpStatusCode.Created);
        Assert.Empty(calculation.Lines);
        Assert.Equal(0m, calculation.Total);
    }

    [Fact]
    public async Task CalculateSalaryForMonthAlreadyFinalizedReturns409()
    {
        await Read<SalaryCalculationResource>(await SendCalculate(2026, 5), HttpStatusCode.Created);

        var response = await SendCalculate(2026, 5);

        await ReadProblem(response, HttpStatusCode.Conflict, "salary-calculation-already-exists");
    }

    [Fact]
    public async Task CalculateSalaryForMonthThatHasNotEndedReturns409()
    {
        var response = await SendCalculate(2026, 6);

        await ReadProblem(response, HttpStatusCode.Conflict, "salary-calculation-can-be-done-only-on-ended-month");
    }

    [Fact]
    public async Task CalculateSalaryForCurrentMonthIsAllowedOnceTheMonthHasEnded()
    {
        MoveClockTo(new DateOnly(2026, 7, 1));

        var response = await SendCalculate(2026, 6);

        await Read<SalaryCalculationResource>(response, HttpStatusCode.Created);
    }

    [Theory]
    [InlineData(2026, 0)]
    [InlineData(2026, 13)]
    [InlineData(0, 5)]
    public async Task CalculateSalaryWithInvalidMonthReturns400(int year, int month)
    {
        var response = await SendCalculate(year, month);

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    // Get

    [Fact]
    public async Task GetUnknownSalaryCalculationReturns404()
    {
        var response = await Client.GetAsync($"{SalaryCalculationsUrl}/{Guid.NewGuid()}");

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // List

    [Fact]
    public async Task ListSalaryCalculationsWithoutCalculationsReturnsEmptyList()
    {
        var response = await Client.GetAsync(SalaryCalculationsUrl);

        var calculations = await Read<CollectionResource<SalaryCalculationResource>>(response);
        Assert.Empty(calculations.Items);
    }

    [Fact]
    public async Task ListSalaryCalculationsReturnsNewestMonthFirst()
    {
        var april = await Calculate(2026, 4);
        var may = await Calculate(2026, 5);
        var march = await Calculate(2026, 3);

        var response = await Client.GetAsync(SalaryCalculationsUrl);

        var calculations = await Read<CollectionResource<SalaryCalculationResource>>(response);
        Guid[] expected = [may.Id, april.Id, march.Id];
        Assert.Equal(expected, calculations.Items.Select(calculation => calculation.Id));
    }

    // Revoke

    [Fact]
    public async Task RevokeSalaryCalculationReturnsTheRevokedCalculation()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await ReportTime(anna.Id, May(4), At(9), At(12));
        var calculation = await Calculate(2026, 5);

        var response = await SendRevoke(calculation.Id);

        var revoked = await Read<SalaryCalculationResource>(response);
        Assert.Equal(calculation.Id, revoked.Id);
        Assert.Equal("Revoked", revoked.Status);
        Assert.NotNull(revoked.RevokedAt);
        Assert.Equal(calculation.Total, revoked.Total);
        Assert.Equal(calculation.Lines, revoked.Lines);

        var fetched = await Read<SalaryCalculationResource>(await Client.GetAsync($"{SalaryCalculationsUrl}/{calculation.Id}"));
        Assert.Equal("Revoked", fetched.Status);
    }

    [Fact]
    public async Task RevokeSalaryCalculationTwiceReturns409()
    {
        var calculation = await Calculate(2026, 5);
        await Read<SalaryCalculationResource>(await SendRevoke(calculation.Id));

        var response = await SendRevoke(calculation.Id);

        await ReadProblem(response, HttpStatusCode.Conflict, "salary-calculation-has-already-been-revoked");
    }

    [Fact]
    public async Task RevokeUnknownSalaryCalculationReturns404()
    {
        var response = await SendRevoke(Guid.NewGuid());

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task RevokedMonthCanBeCalculatedAgain()
    {
        var first = await Calculate(2026, 5);
        await Read<SalaryCalculationResource>(await SendRevoke(first.Id));

        var second = await Calculate(2026, 5);

        Assert.NotEqual(first.Id, second.Id);
        Assert.Equal("Finalized", second.Status);

        var calculations = await Read<CollectionResource<SalaryCalculationResource>>(await Client.GetAsync(SalaryCalculationsUrl));
        Assert.Equal(2, calculations.Items.Count);
    }

    // Salary calculations of one employee

    [Fact]
    public async Task ListEmployeeSalaryCalculationsReturnsOnlyTheEmployeesLinesAndTheirSum()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        var janis = await CreateEmployee("020292-54321", "janis@inbox.lv", hourlyRate: 14m);
        await ReportTime(anna.Id, May(4), At(9), At(12));    // 3 hours at 15.50
        await ReportTime(janis.Id, May(4), At(9), At(11));   // 2 hours at 14.00
        var calculation = await Calculate(2026, 5);

        var response = await Client.GetAsync(EmployeeSalaryCalculationsUrl(anna.Id));

        var items = await Read<CollectionResource<EmployeeSalaryCalculationResource>>(response);
        var item = Assert.Single(items.Items);
        Assert.Equal(calculation.Id, item.SalaryCalculationId);
        Assert.Equal(2026, item.Year);
        Assert.Equal(5, item.Month);
        Assert.Equal("Finalized", item.Status);
        Assert.Equal(46.50m, item.Total);
        Assert.Equal(anna.Id, Assert.Single(item.Lines).EmployeeId);
    }

    [Fact]
    public async Task ListEmployeeSalaryCalculationsLeavesOutMonthsWithoutTheEmployee()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await ReportTime(anna.Id, May(4), At(9), At(12));
        await Calculate(2026, 4);
        var may = await Calculate(2026, 5);

        var response = await Client.GetAsync(EmployeeSalaryCalculationsUrl(anna.Id));

        var items = await Read<CollectionResource<EmployeeSalaryCalculationResource>>(response);
        Assert.Equal(may.Id, Assert.Single(items.Items).SalaryCalculationId);
    }

    [Fact]
    public async Task ListEmployeeSalaryCalculationsOfEmployeeNeverPaidReturnsEmptyList()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await Calculate(2026, 5);

        var response = await Client.GetAsync(EmployeeSalaryCalculationsUrl(anna.Id));

        var items = await Read<CollectionResource<EmployeeSalaryCalculationResource>>(response);
        Assert.Empty(items.Items);
    }

    [Fact]
    public async Task ListEmployeeSalaryCalculationsOfUnknownEmployeeReturns404()
    {
        var response = await Client.GetAsync(EmployeeSalaryCalculationsUrl(Guid.NewGuid()));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // Preview

    [Fact]
    public async Task PreviewSalaryReturnsLinesAndTotalWithoutStoringAnything()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await ReportTime(anna.Id, May(4), At(9), At(12));    // 3 hours
        await ReportTime(anna.Id, May(5), At(9), At(17));    // 8 hours

        var response = await Client.GetAsync(PreviewUrl(anna.Id, 2026, 5));

        var preview = await Read<SalaryPreviewResource>(response);
        Assert.Equal(anna.Id, preview.EmployeeId);
        Assert.Equal(2026, preview.Year);
        Assert.Equal(5, preview.Month);
        Assert.Equal(170.50m, preview.Total);
        Assert.Equal(660, Assert.Single(preview.Lines).Minutes);

        var calculations = await Read<CollectionResource<SalaryCalculationResource>>(await Client.GetAsync(SalaryCalculationsUrl));
        Assert.Empty(calculations.Items);
    }

    [Fact]
    public async Task PreviewSalaryIsAvailableForTheCurrentMonth()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await ReportTime(anna.Id, new DateOnly(2026, 6, 12), At(9), At(11));

        var response = await Client.GetAsync(PreviewUrl(anna.Id, 2026, 6));

        var preview = await Read<SalaryPreviewResource>(response);
        Assert.Equal(31m, preview.Total);
    }

    [Fact]
    public async Task PreviewSalaryMatchesTheCalculationOfTheSameMonth()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.55m);
        await ReportTime(anna.Id, May(4), At(9), At(9, 20));
        await ReportTime(anna.Id, May(5), At(9), At(9, 20));
        await ReportTime(anna.Id, May(6), At(9), At(9, 20));

        var preview = await Read<SalaryPreviewResource>(await Client.GetAsync(PreviewUrl(anna.Id, 2026, 5)));
        var calculation = await Calculate(2026, 5);

        Assert.Equal(15.55m, preview.Total);
        Assert.Equal(calculation.Total, preview.Total);
        Assert.Equal(calculation.Lines, preview.Lines);
    }

    [Fact]
    public async Task PreviewSalaryForMonthWithoutTimeEntriesReturnsZero()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);

        var response = await Client.GetAsync(PreviewUrl(anna.Id, 2026, 5));

        var preview = await Read<SalaryPreviewResource>(response);
        Assert.Equal(0m, preview.Total);
        Assert.Empty(preview.Lines);
    }

    [Theory]
    [InlineData("year=2026&month=0")]
    [InlineData("year=2026&month=13")]
    [InlineData("year=2026")]
    [InlineData("month=5")]
    public async Task PreviewSalaryWithInvalidOrMissingMonthReturns400(string query)
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);

        var response = await Client.GetAsync($"api/v1/employees/{anna.Id}/salary-preview?{query}");

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task PreviewSalaryOfUnknownEmployeeReturns404()
    {
        var response = await Client.GetAsync(PreviewUrl(Guid.NewGuid(), 2026, 5));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // Month lock

    [Fact]
    public async Task ReportTimeInFinalizedMonthReturns409()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await Calculate(2026, 5);

        var response = await SendReportTime(anna.Id, May(4), At(9), At(12));

        await ReadProblem(response, HttpStatusCode.Conflict, "month-finalized");
    }

    [Fact]
    public async Task UpdateTimeEntryInFinalizedMonthReturns409()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        var entry = await ReportTime(anna.Id, May(4), At(9), At(12));
        await Calculate(2026, 5);

        var response = await Client.PutAsJsonAsync(
            $"api/v1/employees/{anna.Id}/time-entries/{entry.Id}", new UpdateTimeEntryRequest(May(4), At(9), At(13)));

        await ReadProblem(response, HttpStatusCode.Conflict, "month-finalized");
    }

    [Fact]
    public async Task DeleteTimeEntryInFinalizedMonthReturns409()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        var entry = await ReportTime(anna.Id, May(4), At(9), At(12));
        await Calculate(2026, 5);

        var response = await Client.DeleteAsync($"api/v1/employees/{anna.Id}/time-entries/{entry.Id}");

        await ReadProblem(response, HttpStatusCode.Conflict, "month-finalized");
    }

    [Fact]
    public async Task ReportTimeInMonthAfterTheFinalizedOneIsAllowed()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await Calculate(2026, 5);

        var response = await SendReportTime(anna.Id, new DateOnly(2026, 6, 1), At(9), At(12));

        await Read<TimeEntryResource>(response, HttpStatusCode.Created);
    }

    [Fact]
    public async Task ReportTimeIsAllowedAgainAfterTheCalculationIsRevoked()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        var calculation = await Calculate(2026, 5);
        await Read<SalaryCalculationResource>(await SendRevoke(calculation.Id));

        var response = await SendReportTime(anna.Id, May(4), At(9), At(12));

        await Read<TimeEntryResource>(response, HttpStatusCode.Created);
    }

    [Theory]
    [InlineData(2026, 5, 16)]   // inside the finalized month
    [InlineData(2026, 4, 16)]   // before it: the rate would still apply in the finalized month
    public async Task ChangeRateEffectiveOnOrBeforeTheLastFinalizedDayReturns409(int year, int month, int day)
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await Calculate(2026, 5);

        var response = await SendChangeRate(anna.Id, new DateOnly(year, month, day), 17m);

        await ReadProblem(response, HttpStatusCode.Conflict, "invalid-rate-effective-date");
    }

    [Fact]
    public async Task ChangeRateEffectiveAfterTheLastFinalizedDayIsAllowed()
    {
        var anna = await CreateEmployee("010190-12345", "anna@inbox.lv", hourlyRate: 15.50m);
        await Calculate(2026, 5);

        var response = await SendChangeRate(anna.Id, new DateOnly(2026, 6, 1), 17m);

        var employee = await Read<EmployeeResource>(response);
        Assert.Equal(17m, employee.CurrentEmployment!.HourlyRate);
    }

    // Links

    [Fact]
    public async Task FinalizedCalculationLinksToItselfAndToItsRevocation()
    {
        var calculation = await Calculate(2026, 5);

        Assert.NotNull(calculation.Links);
        Assert.Equal("GET", calculation.Links["self"].Method);
        Assert.Equal($"/{SalaryCalculationsUrl}/{calculation.Id}", new Uri(calculation.Links["self"].Href).AbsolutePath);
        Assert.Equal("POST", calculation.Links["revokeSalaryCalculation"].Method);
        Assert.Equal($"/{SalaryCalculationsUrl}/{calculation.Id}/revocation", new Uri(calculation.Links["revokeSalaryCalculation"].Href).AbsolutePath);
    }

    [Fact]
    public async Task RevokedCalculationNoLongerOffersRevocation()
    {
        var calculation = await Calculate(2026, 5);

        var response = await Client.PostAsync(calculation.Links!["revokeSalaryCalculation"].Href, content: null);

        var revoked = await Read<SalaryCalculationResource>(response);
        Assert.NotNull(revoked.Links);
        Assert.Contains("self", revoked.Links.Keys);
        Assert.DoesNotContain("revokeSalaryCalculation", revoked.Links.Keys);
    }

    // Helpers. "Send" methods return the raw response, for the test's own assertions.
    // The others are for arranging a test: they check that the call succeeded.

    private static DateOnly May(int day) => new(2026, 5, day);

    private static TimeOnly At(int hour, int minute = 0) => new(hour, minute);

    private static string EmployeeSalaryCalculationsUrl(Guid employeeId) => $"api/v1/employees/{employeeId}/salary-calculations";

    private static string PreviewUrl(Guid employeeId, int year, int month) =>
        $"api/v1/employees/{employeeId}/salary-preview?year={year}&month={month}";

    private Task<HttpResponseMessage> SendCalculate(int year, int month) =>
        Client.PostAsJsonAsync(SalaryCalculationsUrl, new CalculateSalaryRequest(year, month));

    private async Task<SalaryCalculationResource> Calculate(int year, int month) =>
        await Read<SalaryCalculationResource>(await SendCalculate(year, month), HttpStatusCode.Created);

    private Task<HttpResponseMessage> SendRevoke(Guid salaryCalculationId) =>
        Client.PostAsync($"{SalaryCalculationsUrl}/{salaryCalculationId}/revocation", content: null);

    private async Task<EmployeeResource> CreateEmployee(string personalCode, string email, decimal hourlyRate)
    {
        var request = new CreateEmployeeRequest(personalCode, "Anna", "Ozola", email, Start, hourlyRate);

        return await Read<EmployeeResource>(await Client.PostAsJsonAsync("api/v1/employees", request), HttpStatusCode.Created);
    }

    private Task<HttpResponseMessage> SendReportTime(Guid employeeId, DateOnly workDate, TimeOnly fromTime, TimeOnly toTime) =>
        Client.PostAsJsonAsync($"api/v1/employees/{employeeId}/time-entries", new ReportTimeRequest(workDate, fromTime, toTime));

    private async Task<TimeEntryResource> ReportTime(Guid employeeId, DateOnly workDate, TimeOnly fromTime, TimeOnly toTime) =>
        await Read<TimeEntryResource>(await SendReportTime(employeeId, workDate, fromTime, toTime), HttpStatusCode.Created);

    private Task<HttpResponseMessage> SendChangeRate(Guid employeeId, DateOnly effectiveFrom, decimal hourlyRate) =>
        Client.PostAsJsonAsync($"api/v1/employees/{employeeId}/hourly-rate", new ChangeRateRequest(effectiveFrom, hourlyRate));
}
