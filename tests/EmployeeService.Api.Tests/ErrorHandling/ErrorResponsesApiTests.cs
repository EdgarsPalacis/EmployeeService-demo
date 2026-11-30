using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EmployeeService.Api.Employees;
using EmployeeService.Api.Tests.Support;

namespace EmployeeService.Api.Tests.ErrorHandling;

/// <summary>
/// Every error response carries the id of its request, whoever built the response:
/// the framework's validation, or the service's own exception handler.
/// </summary>
public sealed class ErrorResponsesApiTests : ApiTestBase
{
    private const string EmployeesUrl = "api/v1/employees";

    private static CreateEmployeeRequest AnnaRequest() =>
        new("010190-12345", "Anna", "Ozola", "anna@inbox.lv", new DateOnly(2026, 1, 1), 15.50m);

    [Fact]
    public async Task ValidationProblemCarriesATraceId()
    {
        var response = await Client.PostAsJsonAsync(EmployeesUrl, AnnaRequest() with { HourlyRate = 0m });

        var problem = await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
        AssertHasTraceId(problem);
    }

    [Fact]
    public async Task NotFoundProblemCarriesATraceId()
    {
        var response = await Client.GetAsync($"{EmployeesUrl}/{Guid.NewGuid()}");

        var problem = await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
        AssertHasTraceId(problem);
    }

    [Fact]
    public async Task BusinessRuleProblemCarriesATraceId()
    {
        await Client.PostAsJsonAsync(EmployeesUrl, AnnaRequest());

        var response = await Client.PostAsJsonAsync(EmployeesUrl, AnnaRequest());

        var problem = await ReadProblem(response, HttpStatusCode.Conflict, "personal-code-already-registered");
        AssertHasTraceId(problem);
    }

    private static void AssertHasTraceId(JsonElement problem)
    {
        Assert.True(problem.TryGetProperty("traceId", out var traceId));
        Assert.False(string.IsNullOrWhiteSpace(traceId.GetString()));
    }
}
