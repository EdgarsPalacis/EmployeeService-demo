using System.Net;
using System.Net.Http.Json;
using EmployeeService.Api.Common;
using EmployeeService.Api.Employees;
using EmployeeService.Api.Tests.Support;

namespace EmployeeService.Api.Tests.Employees;

public sealed class EmployeeLinksApiTests : ApiTestBase
{
    private const string EmployeesUrl = "api/v1/employees";

    // Today is 15 June 2026 (see ApiFactory).
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly March31 = new(2026, 3, 31);
    private static readonly DateOnly July1 = new(2026, 7, 1);

    [Fact]
    public async Task EveryEmployeeHasTheLinksThatAreAlwaysAvailable()
    {
        var anna = await CreateAnna(Start);

        var links = LinksOf(anna);
        AssertLink(links, "self", "GET", $"/{EmployeesUrl}/{anna.Id}");
        AssertLink(links, "updateEmployee", "PUT", $"/{EmployeesUrl}/{anna.Id}");
        AssertLink(links, "listEmploymentPeriods", "GET", $"/{EmployeesUrl}/{anna.Id}/employment-periods");
        AssertLink(links, "listTimeEntries", "GET", $"/{EmployeesUrl}/{anna.Id}/time-entries");
        AssertLink(links, "previewSalary", "GET", $"/{EmployeesUrl}/{anna.Id}/salary-preview");
        AssertLink(links, "listEmployeeSalaryCalculations", "GET", $"/{EmployeesUrl}/{anna.Id}/salary-calculations");
    }

    [Fact]
    public async Task EmployedEmployeeCanLeaveChangeRateAndReportTime()
    {
        var anna = await CreateAnna(Start);

        var links = LinksOf(anna);
        AssertLink(links, "leaveEmployee", "POST", $"/{EmployeesUrl}/{anna.Id}/termination");
        AssertLink(links, "changeRate", "POST", $"/{EmployeesUrl}/{anna.Id}/hourly-rate");
        AssertLink(links, "reportTime", "POST", $"/{EmployeesUrl}/{anna.Id}/time-entries");
        Assert.DoesNotContain("undoLeave", links.Keys);
        Assert.DoesNotContain("rejoinEmployee", links.Keys);
    }

    [Fact]
    public async Task EmployeeWhoHasLeftCanUndoTheLeaveOrRejoin()
    {
        var anna = await CreateAnna(Start);

        var left = await Leave(anna.Id, March31);

        var links = LinksOf(left);
        AssertLink(links, "undoLeave", "DELETE", $"/{EmployeesUrl}/{anna.Id}/termination");
        AssertLink(links, "rejoinEmployee", "POST", $"/{EmployeesUrl}/{anna.Id}/employment-periods");
        Assert.DoesNotContain("leaveEmployee", links.Keys);
        Assert.DoesNotContain("changeRate", links.Keys);
        Assert.DoesNotContain("reportTime", links.Keys);
    }

    [Fact]
    public async Task EmployeeWhoStartsInTheFutureCanLeaveButCannotReportTimeYet()
    {
        var anna = await CreateAnna(July1);

        var links = LinksOf(anna);
        Assert.Contains("leaveEmployee", links.Keys);
        Assert.Contains("changeRate", links.Keys);
        Assert.DoesNotContain("reportTime", links.Keys);
    }

    [Fact]
    public async Task EmployeeWithALeaveDateInTheFutureCanStillReportTime()
    {
        var anna = await CreateAnna(Start);

        var leaving = await Leave(anna.Id, July1);

        var links = LinksOf(leaving);
        Assert.Contains("reportTime", links.Keys);
        Assert.Contains("undoLeave", links.Keys);
        Assert.DoesNotContain("leaveEmployee", links.Keys);
    }

    [Fact]
    public async Task SelfLinkLeadsBackToTheEmployee()
    {
        var anna = await CreateAnna(Start);

        var response = await Client.GetAsync(LinksOf(anna)["self"].Href);

        var fetched = await Read<EmployeeResource>(response);
        Assert.Equal(anna.Id, fetched.Id);
    }

    [Fact]
    public async Task LinksCanBeFollowedWithoutBuildingAnyUrl()
    {
        var anna = await CreateAnna(Start);

        // Leave through the link, then undo the leave through the link the answer offers.
        var leaveLink = LinksOf(anna)["leaveEmployee"];
        var left = await Read<EmployeeResource>(await Client.PostAsJsonAsync(leaveLink.Href, new EndEmploymentRequest(March31)));

        var undoLink = LinksOf(left)["undoLeave"];
        Assert.Equal("DELETE", undoLink.Method);
        var back = await Read<EmployeeResource>(await Client.DeleteAsync(undoLink.Href));

        Assert.True(back.IsCurrentlyEmployed);
        Assert.Contains("leaveEmployee", LinksOf(back).Keys);
    }

    [Fact]
    public async Task EmployeesInAListCarryTheirOwnLinks()
    {
        var anna = await CreateAnna(Start);

        var page = await Read<PagedResource<EmployeeResource>>(await Client.GetAsync(EmployeesUrl));

        var listed = Assert.Single(page.Items);
        AssertLink(LinksOf(listed), "self", "GET", $"/{EmployeesUrl}/{anna.Id}");
    }

    private static IReadOnlyDictionary<string, Link> LinksOf(EmployeeResource employee)
    {
        Assert.NotNull(employee.Links);

        return employee.Links;
    }

    private static void AssertLink(IReadOnlyDictionary<string, Link> links, string name, string method, string path)
    {
        Assert.Contains(name, links.Keys);
        Assert.Equal(method, links[name].Method);
        Assert.Equal(path, new Uri(links[name].Href).AbsolutePath);
    }

    private async Task<EmployeeResource> CreateAnna(DateOnly startDate)
    {
        var request = new CreateEmployeeRequest("010190-12345", "Anna", "Ozola", "anna@inbox.lv", startDate, 15.50m);

        return await Read<EmployeeResource>(await Client.PostAsJsonAsync(EmployeesUrl, request), HttpStatusCode.Created);
    }

    private async Task<EmployeeResource> Leave(Guid employeeId, DateOnly endDate) =>
        await Read<EmployeeResource>(await Client.PostAsJsonAsync($"{EmployeesUrl}/{employeeId}/termination", new EndEmploymentRequest(endDate)));
}
