using System.Net;
using System.Net.Http.Json;
using EmployeeService.Api.Common;
using EmployeeService.Api.Employees;
using EmployeeService.Api.Tests.Support;

namespace EmployeeService.Api.Tests.Employees;

public sealed class EmployeesApiTests : ApiTestBase
{
    private const string EmployeesUrl = "/api/v1/employees";

    // Today is 15 June 2026 (see ApiFactory). Anna joined on 1 January.
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly March1 = new(2026, 3, 1);
    private static readonly DateOnly March31 = new(2026, 3, 31);
    private static readonly DateOnly May1 = new(2026, 5, 1);
    private static readonly DateOnly June30 = new(2026, 6, 30);
    private static readonly DateOnly July1 = new(2026, 7, 1);

    // Create

    [Fact]
    public async Task CreateReturns201WithTheEmployee()
    {
        var response = await Client.PostAsJsonAsync(EmployeesUrl, AnnaRequest());

        var employee = await Read<EmployeeResource>(response, HttpStatusCode.Created);
        Assert.NotEqual(Guid.Empty, employee.Id);
        Assert.Equal("010190-12345", employee.PersonalCode);
        Assert.Equal("Anna", employee.FirstName);
        Assert.Equal("Ozola", employee.LastName);
        Assert.Equal("anna@inbox.lv", employee.Email);
        Assert.True(employee.IsCurrentlyEmployed);
        Assert.NotNull(employee.CurrentEmployment);
        Assert.Equal(Start, employee.CurrentEmployment.StartDate);
        Assert.Null(employee.CurrentEmployment.EndDate);
        Assert.Equal(15.50m, employee.CurrentEmployment.HourlyRate);
    }

    [Fact]
    public async Task CreateReturnsLocationOfTheNewEmployee()
    {
        var response = await Client.PostAsJsonAsync(EmployeesUrl, AnnaRequest());

        var created = await Read<EmployeeResource>(response, HttpStatusCode.Created);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal(EmployeeUrl(created.Id), response.Headers.Location.AbsolutePath);

        var fetched = await Read<EmployeeResource>(await Client.GetAsync(response.Headers.Location));
        Assert.Equal(WithoutLinks(created), WithoutLinks(fetched));
    }

    [Fact]
    public async Task CreateNormalisesPersonalCodeAndEmail()
    {
        var request = AnnaRequest() with { PersonalCode = "01019012345", Email = "Anna@Inbox.LV" };

        var response = await Client.PostAsJsonAsync(EmployeesUrl, request);

        var employee = await Read<EmployeeResource>(response, HttpStatusCode.Created);
        Assert.Equal("010190-12345", employee.PersonalCode);
        Assert.Equal("anna@inbox.lv", employee.Email);
    }

    [Fact]
    public async Task CreateWithFutureStartDateGivesEmployeeWhoIsNotYetEmployed()
    {
        var response = await Client.PostAsJsonAsync(EmployeesUrl, AnnaRequest() with { StartDate = July1 });

        var employee = await Read<EmployeeResource>(response, HttpStatusCode.Created);
        Assert.False(employee.IsCurrentlyEmployed);
        Assert.Null(employee.CurrentEmployment);
    }

    [Fact]
    public async Task CreateWithRegisteredPersonalCodeReturns409WithLinkToTheExistingEmployee()
    {
        var anna = await CreateAnna();
        var request = AnnaRequest() with { Email = "other@inbox.lv" };

        var response = await Client.PostAsJsonAsync(EmployeesUrl, request);

        var problem = await ReadProblem(response, HttpStatusCode.Conflict, "personal-code-already-registered");
        var link = problem.GetProperty("_links").GetProperty("existingEmployee");
        Assert.Equal(EmployeeUrl(anna.Id), new Uri(link.GetProperty("href").GetString()!).AbsolutePath);
        Assert.Equal("GET", link.GetProperty("method").GetString());
    }

    [Fact]
    public async Task CreateWithRegisteredEmailReturns409()
    {
        await CreateAnna();
        var request = AnnaRequest() with { PersonalCode = "020292-54321" };

        var response = await Client.PostAsJsonAsync(EmployeesUrl, request);

        await ReadProblem(response, HttpStatusCode.Conflict, "email-already-registered");
    }

    [Theory]
    [InlineData("12345", "Anna", "anna@inbox.lv", 15.50)]            // personal code is not 11 digits
    [InlineData("010190-12345", "", "anna@inbox.lv", 15.50)]         // empty first name
    [InlineData("010190-12345", "Anna", "not-an-email", 15.50)]      // malformed email
    [InlineData("010190-12345", "Anna", "anna@inbox.lv", 0.0)]       // rate must be positive
    public async Task CreateWithInvalidFieldReturns400(string personalCode, string firstName, string email, double hourlyRate)
    {
        var request = AnnaRequest() with
        {
            PersonalCode = personalCode,
            FirstName = firstName,
            Email = email,
            HourlyRate = (decimal)hourlyRate
        };

        var response = await Client.PostAsJsonAsync(EmployeesUrl, request);

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task CreateWithMissingFieldReturns400()
    {
        // No startDate and no hourlyRate.
        var request = new { personalCode = "010190-12345", firstName = "Anna", lastName = "Ozola", email = "anna@inbox.lv" };

        var response = await Client.PostAsJsonAsync(EmployeesUrl, request);

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    // Get

    [Fact]
    public async Task GetUnknownEmployeeReturns404()
    {
        var response = await Client.GetAsync(EmployeeUrl(Guid.NewGuid()));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task GetWithMalformedIdReturns404()
    {
        var response = await Client.GetAsync(EmployeesUrl + "/not-a-guid");

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // Update

    [Fact]
    public async Task UpdateChangesNamesAndEmail()
    {
        var anna = await CreateAnna();
        var request = new UpdateEmployeeRequest("Annija", "Kalna", "annija@inbox.lv");

        var response = await Client.PutAsJsonAsync(EmployeeUrl(anna.Id), request);

        var updated = await Read<EmployeeResource>(response);
        Assert.Equal("Annija", updated.FirstName);
        Assert.Equal("Kalna", updated.LastName);
        Assert.Equal("annija@inbox.lv", updated.Email);
        Assert.Equal(WithoutLinks(updated), WithoutLinks(await GetEmployee(anna.Id)));
    }

    [Fact]
    public async Task UpdateKeepingTheOwnEmailSucceeds()
    {
        var anna = await CreateAnna();
        var request = new UpdateEmployeeRequest("Annija", anna.LastName, anna.Email);

        var response = await Client.PutAsJsonAsync(EmployeeUrl(anna.Id), request);

        var updated = await Read<EmployeeResource>(response);
        Assert.Equal("Annija", updated.FirstName);
    }

    [Fact]
    public async Task UpdateToEmailOfAnotherEmployeeReturns409()
    {
        var anna = await CreateAnna();
        var janis = await Create(AnnaRequest() with { PersonalCode = "020292-54321", FirstName = "Janis", Email = "janis@inbox.lv" });
        var request = new UpdateEmployeeRequest(janis.FirstName, janis.LastName, anna.Email);

        var response = await Client.PutAsJsonAsync(EmployeeUrl(janis.Id), request);

        await ReadProblem(response, HttpStatusCode.Conflict, "email-already-registered");
    }

    [Fact]
    public async Task UpdateUnknownEmployeeReturns404()
    {
        var request = new UpdateEmployeeRequest("Anna", "Ozola", "anna@inbox.lv");

        var response = await Client.PutAsJsonAsync(EmployeeUrl(Guid.NewGuid()), request);

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // Leave

    [Fact]
    public async Task LeaveWithPastEndDateEndsTheEmployment()
    {
        var anna = await CreateAnna();

        var response = await SendLeave(anna.Id, March31);

        var employee = await Read<EmployeeResource>(response);
        Assert.False(employee.IsCurrentlyEmployed);
        Assert.Null(employee.CurrentEmployment);
    }

    [Fact]
    public async Task LeaveWithFutureEndDateKeepsTheEmployeeEmployedUntilThatDate()
    {
        var anna = await CreateAnna();

        var response = await SendLeave(anna.Id, June30);

        var employee = await Read<EmployeeResource>(response);
        Assert.True(employee.IsCurrentlyEmployed);
        Assert.NotNull(employee.CurrentEmployment);
        Assert.Equal(June30, employee.CurrentEmployment.EndDate);

        MoveClockTo(July1);

        var later = await GetEmployee(anna.Id);
        Assert.False(later.IsCurrentlyEmployed);
        Assert.Null(later.CurrentEmployment);
    }

    [Fact]
    public async Task LeaveBeforeTheStartDateReturns409()
    {
        var anna = await CreateAnna();

        var response = await SendLeave(anna.Id, Start.AddDays(-1));

        await ReadProblem(response, HttpStatusCode.Conflict, "invalid-employment-end-date");
    }

    [Fact]
    public async Task LeaveWhenAlreadyLeftReturns409()
    {
        var anna = await CreateAnna();
        await Leave(anna.Id, March31);

        var response = await SendLeave(anna.Id, May1);

        await ReadProblem(response, HttpStatusCode.Conflict, "employee-not-employed");
    }

    [Fact]
    public async Task LeaveWithoutEndDateReturns400()
    {
        var anna = await CreateAnna();

        var response = await Client.PostAsJsonAsync(EmployeeUrl(anna.Id, "termination"), new { });

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    // Undo leave

    [Fact]
    public async Task UndoLeaveMakesTheEmployeeEmployedAgain()
    {
        var anna = await CreateAnna();
        await Leave(anna.Id, March31);

        var response = await Client.DeleteAsync(EmployeeUrl(anna.Id, "termination"));

        var employee = await Read<EmployeeResource>(response);
        Assert.True(employee.IsCurrentlyEmployed);
        Assert.NotNull(employee.CurrentEmployment);
        Assert.Equal(Start, employee.CurrentEmployment.StartDate);
        Assert.Null(employee.CurrentEmployment.EndDate);
    }

    [Fact]
    public async Task UndoLeaveWithoutLeaveReturns409()
    {
        var anna = await CreateAnna();

        var response = await Client.DeleteAsync(EmployeeUrl(anna.Id, "termination"));

        await ReadProblem(response, HttpStatusCode.Conflict, "leave-cannot-be-undone");
    }

    // Re-join

    [Fact]
    public async Task RejoinReturns201AndStartsNewEmploymentPeriod()
    {
        var anna = await CreateAnna();
        await Leave(anna.Id, March31);

        var response = await SendRejoin(anna.Id, May1, 18m);

        var employee = await Read<EmployeeResource>(response, HttpStatusCode.Created);
        Assert.NotNull(response.Headers.Location);
        Assert.Equal(EmployeeUrl(anna.Id, "employment-periods"), response.Headers.Location.AbsolutePath);
        Assert.True(employee.IsCurrentlyEmployed);
        Assert.NotNull(employee.CurrentEmployment);
        Assert.NotEqual(anna.CurrentEmployment!.Id, employee.CurrentEmployment.Id);
        Assert.Equal(May1, employee.CurrentEmployment.StartDate);
        Assert.Equal(18m, employee.CurrentEmployment.HourlyRate);
    }

    [Fact]
    public async Task RejoinWhileEmployedReturns409()
    {
        var anna = await CreateAnna();

        var response = await SendRejoin(anna.Id, May1, 18m);

        await ReadProblem(response, HttpStatusCode.Conflict, "employee-already-employed");
    }

    [Fact]
    public async Task RejoinOnTheLastDayOfThePreviousPeriodReturns409()
    {
        var anna = await CreateAnna();
        await Leave(anna.Id, March31);

        var response = await SendRejoin(anna.Id, March31, 18m);

        await ReadProblem(response, HttpStatusCode.Conflict, "employment-period-overlap");
    }

    // Change rate

    [Fact]
    public async Task ChangeRateEffectiveInThePastChangesTheCurrentRate()
    {
        var anna = await CreateAnna();

        var response = await SendChangeRate(anna.Id, March1, 17m);

        var employee = await Read<EmployeeResource>(response);
        Assert.NotNull(employee.CurrentEmployment);
        Assert.Equal(17m, employee.CurrentEmployment.HourlyRate);
    }

    [Fact]
    public async Task ChangeRateEffectiveInTheFutureAppliesFromThatDate()
    {
        var anna = await CreateAnna();

        var response = await SendChangeRate(anna.Id, July1, 17m);

        var employee = await Read<EmployeeResource>(response);
        Assert.NotNull(employee.CurrentEmployment);
        Assert.Equal(15.50m, employee.CurrentEmployment.HourlyRate);

        MoveClockTo(July1);

        var later = await GetEmployee(anna.Id);
        Assert.NotNull(later.CurrentEmployment);
        Assert.Equal(17m, later.CurrentEmployment.HourlyRate);
    }

    [Fact]
    public async Task ChangeRateNotAfterTheLatestRateReturns409()
    {
        var anna = await CreateAnna();

        var response = await SendChangeRate(anna.Id, Start, 17m);

        await ReadProblem(response, HttpStatusCode.Conflict, "invalid-rate-effective-date");
    }

    [Fact]
    public async Task ChangeRateAfterLeavingReturns409()
    {
        var anna = await CreateAnna();
        await Leave(anna.Id, March31);

        var response = await SendChangeRate(anna.Id, May1, 17m);

        await ReadProblem(response, HttpStatusCode.Conflict, "employee-not-employed");
    }

    [Fact]
    public async Task ChangeRateToZeroReturns400()
    {
        var anna = await CreateAnna();

        var response = await SendChangeRate(anna.Id, March1, 0m);

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    // Employment periods

    [Fact]
    public async Task ListEmploymentPeriodsReturnsTheHistoryNewestFirstWithAllRates()
    {
        var anna = await CreateAnna();
        await Read<EmployeeResource>(await SendChangeRate(anna.Id, March1, 17m));
        await Leave(anna.Id, March31);
        await Read<EmployeeResource>(await SendRejoin(anna.Id, May1, 18m), HttpStatusCode.Created);

        var response = await Client.GetAsync(EmployeeUrl(anna.Id, "employment-periods"));

        var periods = await Read<CollectionResource<EmploymentPeriodResource>>(response);
        Assert.Equal(2, periods.Items.Count);

        var current = periods.Items[0];
        Assert.Equal(May1, current.StartDate);
        Assert.Null(current.EndDate);
        EffectiveRateResource[] currentRates = [new(May1, 18m)];
        Assert.Equal(currentRates, current.HourlyRates);

        var previous = periods.Items[1];
        Assert.Equal(Start, previous.StartDate);
        Assert.Equal(March31, previous.EndDate);
        EffectiveRateResource[] previousRates = [new(Start, 15.50m), new(March1, 17m)];
        Assert.Equal(previousRates, previous.HourlyRates);
    }

    [Fact]
    public async Task ListEmploymentPeriodsOfUnknownEmployeeReturns404()
    {
        var response = await Client.GetAsync(EmployeeUrl(Guid.NewGuid(), "employment-periods"));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // Helpers. The "Send" methods return the raw response, for the test's own assertions.
    // The others are for arranging a test: they check that the call succeeded.

    // Two resources with the same links still hold two separate link objects,
    // so the data is compared without them. The links have their own tests.
    private static EmployeeResource WithoutLinks(EmployeeResource employee) => employee with { Links = null };

    private static CreateEmployeeRequest AnnaRequest() => new(
        PersonalCode: "010190-12345",
        FirstName: "Anna",
        LastName: "Ozola",
        Email: "anna@inbox.lv",
        StartDate: Start,
        HourlyRate: 15.50m);

    private static string EmployeeUrl(Guid employeeId, string? subPath = null) =>
        subPath is null ? $"{EmployeesUrl}/{employeeId}" : $"{EmployeesUrl}/{employeeId}/{subPath}";

    private Task<EmployeeResource> CreateAnna() => Create(AnnaRequest());

    private async Task<EmployeeResource> Create(CreateEmployeeRequest request) =>
        await Read<EmployeeResource>(await Client.PostAsJsonAsync(EmployeesUrl, request), HttpStatusCode.Created);

    private async Task<EmployeeResource> GetEmployee(Guid employeeId) =>
        await Read<EmployeeResource>(await Client.GetAsync(EmployeeUrl(employeeId)));

    private async Task Leave(Guid employeeId, DateOnly endDate) =>
        await Read<EmployeeResource>(await SendLeave(employeeId, endDate));

    private Task<HttpResponseMessage> SendLeave(Guid employeeId, DateOnly endDate) =>
        Client.PostAsJsonAsync(EmployeeUrl(employeeId, "termination"), new EndEmploymentRequest(endDate));

    private Task<HttpResponseMessage> SendRejoin(Guid employeeId, DateOnly startDate, decimal hourlyRate) =>
        Client.PostAsJsonAsync(EmployeeUrl(employeeId, "employment-periods"), new RejoinEmployeeRequest(startDate, hourlyRate));

    private Task<HttpResponseMessage> SendChangeRate(Guid employeeId, DateOnly effectiveFrom, decimal hourlyRate) =>
        Client.PostAsJsonAsync(EmployeeUrl(employeeId, "hourly-rate"), new ChangeRateRequest(effectiveFrom, hourlyRate));
}
