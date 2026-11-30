using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace EmployeeService.Api.Tests.Support;

/// <summary>
/// Base of the API tests. xUnit creates a new instance of the test class for every test,
/// so every test gets its own application and its own empty database.
/// </summary>
public abstract class ApiTestBase : IDisposable
{
    private const string ProblemContentType = "application/problem+json";
    private const string ProblemTypePrefix = "urn:employee-service:problem:";

    private readonly ApiFactory _factory = new();

    protected ApiTestBase()
    {
        Client = _factory.CreateClient();
    }

    protected HttpClient Client { get; }

    protected static DateOnly Today => ApiFactory.Today;

    /// <summary>Moves the application's clock forward to noon of the given date.</summary>
    protected void MoveClockTo(DateOnly date) =>
        _factory.Clock.SetUtcNow(new DateTimeOffset(date.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero));

    /// <summary>Checks the status code and reads the body as the given resource.</summary>
    protected static async Task<T> Read<T>(HttpResponseMessage response, HttpStatusCode expectedStatus = HttpStatusCode.OK)
        where T : class
    {
        Assert.Equal(expectedStatus, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<T>();
        Assert.NotNull(body);

        return body;
    }

    /// <summary>
    /// Checks that the response is a Problem Details document with the given status and code,
    /// and returns it for further checks.
    /// </summary>
    protected static async Task<JsonElement> ReadProblem(HttpResponseMessage response, HttpStatusCode expectedStatus, string expectedCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(ProblemContentType, response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)expectedStatus, problem.GetProperty("status").GetInt32());
        Assert.Equal(expectedCode, problem.GetProperty("code").GetString());
        Assert.Equal(ProblemTypePrefix + expectedCode, problem.GetProperty("type").GetString());

        return problem;
    }

    public void Dispose()
    {
        Client.Dispose();
        _factory.Dispose();
        GC.SuppressFinalize(this);
    }
}
