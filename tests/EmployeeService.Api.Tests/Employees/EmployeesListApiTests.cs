using System.Net;
using System.Net.Http.Json;
using EmployeeService.Api.Common;
using EmployeeService.Api.Employees;
using EmployeeService.Api.Tests.Support;

namespace EmployeeService.Api.Tests.Employees;

public sealed class EmployeesListApiTests : ApiTestBase
{
    private const string EmployeesUrl = "api/v1/employees";

    [Fact]
    public async Task ListEmployeesWithoutEmployeesReturnsEmptyPage()
    {
        var response = await Client.GetAsync(EmployeesUrl);

        var page = await Read<PagedResource<EmployeeResource>>(response);
        Assert.Empty(page.Items);
        Assert.Equal(1, page.Page);
        Assert.Equal(20, page.PageSize);
        Assert.Equal(0, page.TotalCount);
        Assert.Equal(0, page.TotalPages);
        Assert.NotNull(page.Links);
        Assert.Contains("self", page.Links.Keys);
        Assert.DoesNotContain("next", page.Links.Keys);
        Assert.DoesNotContain("previous", page.Links.Keys);
    }

    [Fact]
    public async Task ListEmployeesReturnsEmployeesOrderedByLastNameThenFirstName()
    {
        await CreateEmployee("010190-12345", "Zane", "Ozola");
        await CreateEmployee("020292-54321", "Anna", "Ozola");
        await CreateEmployee("030393-11111", "Janis", "Berzins");

        var response = await Client.GetAsync(EmployeesUrl);

        var page = await Read<PagedResource<EmployeeResource>>(response);
        string[] expected = ["Janis Berzins", "Anna Ozola", "Zane Ozola"];
        Assert.Equal(expected, page.Items.Select(employee => $"{employee.FirstName} {employee.LastName}"));
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(1, page.TotalPages);
    }

    [Fact]
    public async Task ListEmployeesIncludesFormerEmployees()
    {
        var anna = await CreateEmployee("010190-12345", "Anna", "Ozola");
        var leave = await Client.PostAsJsonAsync($"{EmployeesUrl}/{anna.Id}/termination", new EndEmploymentRequest(new DateOnly(2026, 3, 31)));
        await Read<EmployeeResource>(leave);

        var page = await Read<PagedResource<EmployeeResource>>(await Client.GetAsync(EmployeesUrl));

        var listed = Assert.Single(page.Items);
        Assert.Equal(anna.Id, listed.Id);
        Assert.False(listed.IsCurrentlyEmployed);
    }

    [Fact]
    public async Task FirstPageLinksToTheNextPageOnly()
    {
        await CreateThreeEmployees();

        var response = await Client.GetAsync($"{EmployeesUrl}?page=1&pageSize=2");

        var page = await Read<PagedResource<EmployeeResource>>(response);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(1, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.NotNull(page.Links);
        Assert.Equal("GET", page.Links["next"].Method);
        Assert.Equal("?page=2&pageSize=2", new Uri(page.Links["next"].Href).Query);
        Assert.DoesNotContain("previous", page.Links.Keys);
    }

    [Fact]
    public async Task NextLinkLeadsToTheRestOfTheList()
    {
        await CreateThreeEmployees();
        var first = await Read<PagedResource<EmployeeResource>>(await Client.GetAsync($"{EmployeesUrl}?page=1&pageSize=2"));

        var response = await Client.GetAsync(first.Links!["next"].Href);

        var second = await Read<PagedResource<EmployeeResource>>(response);
        Assert.Equal("Zane", Assert.Single(second.Items).FirstName);
        Assert.Equal(2, second.Page);
        Assert.NotNull(second.Links);
        Assert.Equal("?page=1&pageSize=2", new Uri(second.Links["previous"].Href).Query);
        Assert.DoesNotContain("next", second.Links.Keys);
    }

    [Fact]
    public async Task PageBeyondTheLastIsEmpty()
    {
        await CreateThreeEmployees();

        var response = await Client.GetAsync($"{EmployeesUrl}?page=5&pageSize=2");

        var page = await Read<PagedResource<EmployeeResource>>(response);
        Assert.Empty(page.Items);
        Assert.Equal(3, page.TotalCount);
    }

    [Theory]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("pageSize=0")]
    [InlineData("pageSize=101")]
    [InlineData("page=abc")]
    public async Task ListEmployeesWithInvalidPagingReturns400(string query)
    {
        var response = await Client.GetAsync($"{EmployeesUrl}?{query}");

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task LargestAllowedPageSizeIsAccepted()
    {
        var response = await Client.GetAsync($"{EmployeesUrl}?pageSize=100");

        var page = await Read<PagedResource<EmployeeResource>>(response);
        Assert.Equal(100, page.PageSize);
    }

    private async Task CreateThreeEmployees()
    {
        await CreateEmployee("010190-12345", "Zane", "Ozola");
        await CreateEmployee("020292-54321", "Anna", "Ozola");
        await CreateEmployee("030393-11111", "Janis", "Berzins");
    }

    private async Task<EmployeeResource> CreateEmployee(string personalCode, string firstName, string lastName)
    {
        var email = $"{firstName}.{lastName}@inbox.lv";
        var request = new CreateEmployeeRequest(personalCode, firstName, lastName, email, new DateOnly(2026, 1, 1), 15.50m);

        return await Read<EmployeeResource>(await Client.PostAsJsonAsync(EmployeesUrl, request), HttpStatusCode.Created);
    }
}
