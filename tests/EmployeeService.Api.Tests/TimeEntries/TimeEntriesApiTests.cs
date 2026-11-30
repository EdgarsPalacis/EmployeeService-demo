using System.Net;
using System.Net.Http.Json;
using EmployeeService.Api.Common;
using EmployeeService.Api.Employees;
using EmployeeService.Api.Tests.Support;
using EmployeeService.Api.TimeEntries;

namespace EmployeeService.Api.Tests.TimeEntries;

public sealed class TimeEntriesApiTests : ApiTestBase
{
    // Today is Monday 15 June 2026 (see ApiFactory). Anna joined on 1 January.
    private static readonly DateOnly Start = new(2026, 1, 1);
    private static readonly DateOnly LastFriday = new(2026, 6, 12);
    private static readonly DateOnly Tomorrow = new(2026, 6, 16);

    // Report time

    [Fact]
    public async Task ReportTimeReturns201WithTimeEntry()
    {
        var anna = await CreateAnna();
        var request = new ReportTimeRequest(LastFriday, At(9), At(12, 30));

        var response = await Client.PostAsJsonAsync(TimeEntriesUrl(anna.Id), request);

        var entry = await Read<TimeEntryResource>(response, HttpStatusCode.Created);
        Assert.NotEqual(Guid.Empty, entry.Id);
        Assert.Equal(LastFriday, entry.WorkDate);
        Assert.Equal(At(9), entry.FromTime);
        Assert.Equal(At(12, 30), entry.ToTime);
        Assert.Equal(210, entry.Minutes);
    }

    [Fact]
    public async Task ReportTimeReturnsLocationOfTheNewTimeEntry()
    {
        var anna = await CreateAnna();
        var request = new ReportTimeRequest(LastFriday, At(9), At(12, 30));

        var response = await Client.PostAsJsonAsync(TimeEntriesUrl(anna.Id), request);
        var createdTimeEntry = await Read<TimeEntryResource>(response, HttpStatusCode.Created);

        Assert.NotNull(response.Headers.Location);
        Assert.Equal($"/{TimeEntryUrl(anna.Id, createdTimeEntry.Id)}", response.Headers.Location.AbsolutePath);

        var fetched = await Read<TimeEntryResource>(await Client.GetAsync(response.Headers.Location));
        Assert.Equal(WithoutLinks(createdTimeEntry), WithoutLinks(fetched));
    }

    [Fact]
    public async Task ReportTimeForTodayIsAllowed()
    {
        var anna = await CreateAnna();

        var response = await SendReportTime(anna.Id, Today, At(9), At(12));

        var entry = await Read<TimeEntryResource>(response, HttpStatusCode.Created);
        Assert.Equal(Today, entry.WorkDate);
    }

    [Fact]
    public async Task ReportTimeForUnknownEmployeeReturns404()
    {
        var response = await SendReportTime(Guid.NewGuid(), LastFriday, At(9), At(12));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task ReportTimeForFutureDateReturns409()
    {
        var anna = await CreateAnna();

        var response = await SendReportTime(anna.Id, Tomorrow, At(9), At(12));

        await ReadProblem(response, HttpStatusCode.Conflict, "time-entry-in-future");
    }

    [Fact]
    public async Task ReportTimeForDateBeforeEmploymentReturns409()
    {
        var anna = await CreateAnna();

        var response = await SendReportTime(anna.Id, Start.AddDays(-1), At(9), At(12));

        await ReadProblem(response, HttpStatusCode.Conflict, "employee-not-employed");
    }

    // Time format

    [Fact]
    public async Task TimesAreAcceptedAndReturnedAsHoursAndMinutes()
    {
        var anna = await CreateAnna();
        var request = new { workDate = "2026-06-12", fromTime = "09:00", toTime = "10:30" };

        var response = await Client.PostAsJsonAsync(TimeEntriesUrl(anna.Id), request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"fromTime\":\"09:00\"", json, StringComparison.Ordinal);
        Assert.Contains("\"toTime\":\"10:30\"", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TimeThatIsNotATimeReturns400()
    {
        var anna = await CreateAnna();
        var request = new { workDate = "2026-06-12", fromTime = "nine", toTime = "10:30" };

        var response = await Client.PostAsJsonAsync(TimeEntriesUrl(anna.Id), request);

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    // Overlap

    [Fact]
    public async Task ReportTimeOverlappingAnotherEntryOfTheDayReturns409()
    {
        var anna = await CreateAnna();
        await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendReportTime(anna.Id, LastFriday, At(11), At(13));

        await ReadProblem(response, HttpStatusCode.Conflict, "time-entry-overlap");
    }

    [Fact]
    public async Task ReportTimeStartingWhenAnotherEntryEndsIsAllowed()
    {
        var anna = await CreateAnna();
        await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendReportTime(anna.Id, LastFriday, At(12), At(13));

        await Read<TimeEntryResource>(response, HttpStatusCode.Created);
    }

    [Fact]
    public async Task ReportTimeAtTheSameTimeAsAnotherEmployeeIsAllowed()
    {
        var anna = await CreateAnna();
        var janis = await CreateEmployee("020292-54321", "Janis", "janis@inbox.lv");
        await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendReportTime(janis.Id, LastFriday, At(9), At(12));

        await Read<TimeEntryResource>(response, HttpStatusCode.Created);
    }

    // Daily limit (12 hours, from appsettings.json)

    [Fact]
    public async Task ReportTimeUpToTheDailyLimitIsAllowed()
    {
        var anna = await CreateAnna();

        var response = await SendReportTime(anna.Id, LastFriday, At(8), At(20));

        var entry = await Read<TimeEntryResource>(response, HttpStatusCode.Created);
        Assert.Equal(12 * 60, entry.Minutes);
    }

    [Fact]
    public async Task ReportTimeAboveTheDailyLimitReturns409()
    {
        var anna = await CreateAnna();
        await ReportTime(anna.Id, LastFriday, At(8), At(20));

        var response = await SendReportTime(anna.Id, LastFriday, At(20), At(20, 1));

        await ReadProblem(response, HttpStatusCode.Conflict, "time-entry-daily-limit-exceeded");
    }

    // Malformed requests

    [Theory]
    [InlineData(12, 0, 12, 0)]   // no duration
    [InlineData(12, 0, 9, 0)]    // ends before it starts
    public async Task ReportTimeWithToTimeNotLaterThanFromTimeReturns400(int fromHour, int fromMinute, int toHour, int toMinute)
    {
        var anna = await CreateAnna();

        var response = await SendReportTime(anna.Id, LastFriday, At(fromHour, fromMinute), At(toHour, toMinute));

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task ReportTimeWithSecondsReturns400()
    {
        var anna = await CreateAnna();

        var response = await SendReportTime(anna.Id, LastFriday, new TimeOnly(9, 0, 30), At(12));

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task ReportTimeWithMissingFieldReturns400()
    {
        var anna = await CreateAnna();

        // No fromTime and no toTime.
        var response = await Client.PostAsJsonAsync(TimeEntriesUrl(anna.Id), new { workDate = "2026-06-12" });

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    // Get

    [Fact]
    public async Task GetUnknownTimeEntryReturns404()
    {
        var anna = await CreateAnna();

        var response = await Client.GetAsync(TimeEntryUrl(anna.Id, Guid.NewGuid()));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task GetTimeEntryOfAnotherEmployeeReturns404()
    {
        var anna = await CreateAnna();
        var janis = await CreateEmployee("020292-54321", "Janis", "janis@inbox.lv");
        var annasEntry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await Client.GetAsync(TimeEntryUrl(janis.Id, annasEntry.Id));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // List

    [Fact]
    public async Task ListTimeEntriesOfEmployeeWithoutEntriesReturnsEmptyList()
    {
        var anna = await CreateAnna();

        var response = await Client.GetAsync(TimeEntriesUrl(anna.Id));

        var entries = await Read<CollectionResource<TimeEntryResource>>(response);
        Assert.Empty(entries.Items);
    }

    [Fact]
    public async Task ListTimeEntriesReturnsTheEmployeesEntriesOldestFirst()
    {
        var anna = await CreateAnna();
        var janis = await CreateEmployee("020292-54321", "Janis", "janis@inbox.lv");
        var fridayAfternoon = await ReportTime(anna.Id, LastFriday, At(13), At(17));
        var today = await ReportTime(anna.Id, Today, At(9), At(12));
        var fridayMorning = await ReportTime(anna.Id, LastFriday, At(9), At(12));
        await ReportTime(janis.Id, LastFriday, At(9), At(12));

        var response = await Client.GetAsync(TimeEntriesUrl(anna.Id));

        var entries = await Read<CollectionResource<TimeEntryResource>>(response);
        TimeEntryResource[] expected = [fridayMorning, fridayAfternoon, today];
        Assert.Equal(expected.Select(WithoutLinks), entries.Items.Select(WithoutLinks));
    }

    [Fact]
    public async Task ListTimeEntriesOfUnknownEmployeeReturns404()
    {
        var response = await Client.GetAsync(TimeEntriesUrl(Guid.NewGuid()));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // Update

    [Fact]
    public async Task UpdateTimeEntryChangesTheDayAndTheTimes()
    {
        var anna = await CreateAnna();
        var entry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendUpdate(anna.Id, entry.Id, Today, At(13), At(17, 30));

        var updated = await Read<TimeEntryResource>(response);
        Assert.Equal(entry.Id, updated.Id);
        Assert.Equal(Today, updated.WorkDate);
        Assert.Equal(At(13), updated.FromTime);
        Assert.Equal(At(17, 30), updated.ToTime);
        Assert.Equal(270, updated.Minutes);

        var fetched = await Read<TimeEntryResource>(await Client.GetAsync(TimeEntryUrl(anna.Id, entry.Id)));
        Assert.Equal(WithoutLinks(updated), WithoutLinks(fetched));
    }

    [Fact]
    public async Task UpdateTimeEntryToTimesOverlappingItsOwnOldTimesIsAllowed()
    {
        var anna = await CreateAnna();
        var entry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendUpdate(anna.Id, entry.Id, LastFriday, At(10), At(13));

        await Read<TimeEntryResource>(response);
    }

    [Fact]
    public async Task UpdateTimeEntryOverlappingAnotherEntryReturns409()
    {
        var anna = await CreateAnna();
        await ReportTime(anna.Id, LastFriday, At(9), At(12));
        var afternoon = await ReportTime(anna.Id, LastFriday, At(13), At(17));

        var response = await SendUpdate(anna.Id, afternoon.Id, LastFriday, At(11), At(17));

        await ReadProblem(response, HttpStatusCode.Conflict, "time-entry-overlap");
    }

    [Fact]
    public async Task UpdateTimeEntryAboveTheDailyLimitReturns409()
    {
        var anna = await CreateAnna();
        await ReportTime(anna.Id, LastFriday, At(8), At(12));
        var afternoon = await ReportTime(anna.Id, LastFriday, At(12), At(20));

        var response = await SendUpdate(anna.Id, afternoon.Id, LastFriday, At(12), At(20, 1));

        await ReadProblem(response, HttpStatusCode.Conflict, "time-entry-daily-limit-exceeded");
    }

    [Fact]
    public async Task UpdateTimeEntryToFutureDateReturns409()
    {
        var anna = await CreateAnna();
        var entry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendUpdate(anna.Id, entry.Id, Tomorrow, At(9), At(12));

        await ReadProblem(response, HttpStatusCode.Conflict, "time-entry-in-future");
    }

    [Fact]
    public async Task UpdateTimeEntryWithToTimeNotLaterThanFromTimeReturns400()
    {
        var anna = await CreateAnna();
        var entry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendUpdate(anna.Id, entry.Id, LastFriday, At(12), At(9));

        await ReadProblem(response, HttpStatusCode.BadRequest, "validation");
    }

    [Fact]
    public async Task UpdateUnknownTimeEntryReturns404()
    {
        var anna = await CreateAnna();

        var response = await SendUpdate(anna.Id, Guid.NewGuid(), LastFriday, At(9), At(12));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task UpdateTimeEntryOfAnotherEmployeeReturns404()
    {
        var anna = await CreateAnna();
        var janis = await CreateEmployee("020292-54321", "Janis", "janis@inbox.lv");
        var annasEntry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendUpdate(janis.Id, annasEntry.Id, LastFriday, At(10), At(12));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // Delete

    [Fact]
    public async Task DeleteTimeEntryReturns204AndRemovesTheEntry()
    {
        var anna = await CreateAnna();
        var entry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await Client.DeleteAsync(TimeEntryUrl(anna.Id, entry.Id));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await ReadProblem(await Client.GetAsync(TimeEntryUrl(anna.Id, entry.Id)), HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task TimeOfDeletedEntryCanBeReportedAgain()
    {
        var anna = await CreateAnna();
        var entry = await ReportTime(anna.Id, LastFriday, At(9), At(12));
        await Client.DeleteAsync(TimeEntryUrl(anna.Id, entry.Id));

        var response = await SendReportTime(anna.Id, LastFriday, At(9), At(12));

        await Read<TimeEntryResource>(response, HttpStatusCode.Created);
    }

    [Fact]
    public async Task DeleteUnknownTimeEntryReturns404()
    {
        var anna = await CreateAnna();

        var response = await Client.DeleteAsync(TimeEntryUrl(anna.Id, Guid.NewGuid()));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    [Fact]
    public async Task DeleteTimeEntryOfAnotherEmployeeReturns404()
    {
        var anna = await CreateAnna();
        var janis = await CreateEmployee("020292-54321", "Janis", "janis@inbox.lv");
        var annasEntry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await Client.DeleteAsync(TimeEntryUrl(janis.Id, annasEntry.Id));

        await ReadProblem(response, HttpStatusCode.NotFound, "not-found");
    }

    // Leaving and reported time

    [Fact]
    public async Task LeaveBeforeTheLastReportedDayReturns409()
    {
        var anna = await CreateAnna();
        await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendLeave(anna.Id, LastFriday.AddDays(-1));

        await ReadProblem(response, HttpStatusCode.Conflict, "invalid-employment-end-date");
    }

    [Fact]
    public async Task LeaveOnTheLastReportedDayIsAllowed()
    {
        var anna = await CreateAnna();
        await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await SendLeave(anna.Id, LastFriday);

        var employee = await Read<EmployeeResource>(response);
        Assert.False(employee.IsCurrentlyEmployed);
    }

    [Fact]
    public async Task ReportTimeAfterTheEmployeeLeftReturns409()
    {
        var anna = await CreateAnna();
        await Read<EmployeeResource>(await SendLeave(anna.Id, LastFriday));

        var response = await SendReportTime(anna.Id, Today, At(9), At(12));

        await ReadProblem(response, HttpStatusCode.Conflict, "employee-not-employed");
    }

    // Links

    [Fact]
    public async Task TimeEntryHasLinksToItselfAndToItsUpdateAndDelete()
    {
        var anna = await CreateAnna();

        var entry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        Assert.NotNull(entry.Links);
        AssertLink(entry.Links, "self", "GET", $"/{TimeEntryUrl(anna.Id, entry.Id)}");
        AssertLink(entry.Links, "updateTimeEntry", "PUT", $"/{TimeEntryUrl(anna.Id, entry.Id)}");
        AssertLink(entry.Links, "deleteTimeEntry", "DELETE", $"/{TimeEntryUrl(anna.Id, entry.Id)}");
    }

    [Fact]
    public async Task TimeEntriesInAListCarryTheirOwnLinks()
    {
        var anna = await CreateAnna();
        var entry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var entries = await Read<CollectionResource<TimeEntryResource>>(await Client.GetAsync(TimeEntriesUrl(anna.Id)));

        var listed = Assert.Single(entries.Items);
        Assert.NotNull(listed.Links);
        AssertLink(listed.Links, "self", "GET", $"/{TimeEntryUrl(anna.Id, entry.Id)}");
    }

    [Fact]
    public async Task DeleteLinkOfATimeEntryCanBeFollowed()
    {
        var anna = await CreateAnna();
        var entry = await ReportTime(anna.Id, LastFriday, At(9), At(12));

        var response = await Client.DeleteAsync(entry.Links!["deleteTimeEntry"].Href);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // Helpers. "Send" methods return the raw response, for the test's own assertions.
    // The others are for arranging a test: they check that the call succeeded.

    private static TimeOnly At(int hour, int minute = 0) => new(hour, minute);

    // Two resources with the same links still hold two separate link objects,
    // so the data is compared without them. The links have their own tests.
    private static TimeEntryResource WithoutLinks(TimeEntryResource entry) => entry with { Links = null };

    private static void AssertLink(IReadOnlyDictionary<string, Link> links, string name, string method, string path)
    {
        Assert.Contains(name, links.Keys);
        Assert.Equal(method, links[name].Method);
        Assert.Equal(path, new Uri(links[name].Href).AbsolutePath);
    }

    private static string TimeEntriesUrl(Guid employeeId) => $"api/v1/employees/{employeeId}/time-entries";

    private static string TimeEntryUrl(Guid employeeId, Guid timeEntryId) => $"{TimeEntriesUrl(employeeId)}/{timeEntryId}";

    private Task<EmployeeResource> CreateAnna() => CreateEmployee("010190-12345", "Anna", "anna@inbox.lv");

    private async Task<EmployeeResource> CreateEmployee(string personalCode, string firstName, string email)
    {
        var request = new CreateEmployeeRequest(personalCode, firstName, "Ozola", email, Start, 15.50m);

        return await Read<EmployeeResource>(await Client.PostAsJsonAsync("api/v1/employees", request), HttpStatusCode.Created);
    }

    private Task<HttpResponseMessage> SendReportTime(Guid employeeId, DateOnly workDate, TimeOnly fromTime, TimeOnly toTime) =>
        Client.PostAsJsonAsync(TimeEntriesUrl(employeeId), new ReportTimeRequest(workDate, fromTime, toTime));

    private async Task<TimeEntryResource> ReportTime(Guid employeeId, DateOnly workDate, TimeOnly fromTime, TimeOnly toTime) =>
        await Read<TimeEntryResource>(await SendReportTime(employeeId, workDate, fromTime, toTime), HttpStatusCode.Created);

    private Task<HttpResponseMessage> SendUpdate(Guid employeeId, Guid timeEntryId, DateOnly workDate, TimeOnly fromTime, TimeOnly toTime) =>
        Client.PutAsJsonAsync(TimeEntryUrl(employeeId, timeEntryId), new UpdateTimeEntryRequest(workDate, fromTime, toTime));

    private Task<HttpResponseMessage> SendLeave(Guid employeeId, DateOnly endDate) =>
        Client.PostAsJsonAsync($"api/v1/employees/{employeeId}/termination", new EndEmploymentRequest(endDate));
}
