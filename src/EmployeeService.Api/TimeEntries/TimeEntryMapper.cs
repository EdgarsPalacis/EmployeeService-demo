using EmployeeService.Api.Common;
using EmployeeService.Application.TimeEntries;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Api.TimeEntries;

internal static class TimeEntryMapper
{
    internal static TimeEntryResource ToResource(TimeEntry timeEntry, LinkFactory linkFactory)
    {
        return new TimeEntryResource(
            Id: timeEntry.Id,
            WorkDate: timeEntry.WorkDate,
            FromTime: timeEntry.TimeRange.From,
            ToTime: timeEntry.TimeRange.To,
            Minutes: timeEntry.TimeRange.Minutes)
        {
            Links = LinksOf(timeEntry, linkFactory)
        };
    }
    
    internal static CollectionResource<TimeEntryResource> ToCollection(IReadOnlyList<TimeEntry> timeEntries, LinkFactory linkFactory)
    {
        return new CollectionResource<TimeEntryResource>(timeEntries.Select(te => ToResource(te, linkFactory)).ToList());
    }

    internal static UpdateTimeEntryCommand ToUpdateCommand(Guid employeeId, Guid timeEntryId, UpdateTimeEntryRequest request)
    {
        return new UpdateTimeEntryCommand(
            EmployeeId: employeeId,
            TimeEntryId: timeEntryId,
            WorkDate: request.WorkDate,
            FromTime: request.FromTime,
            ToTime: request.ToTime
        );
    }

    internal static ReportTimeCommand ToReportTimeCommand(Guid employeeId, ReportTimeRequest request)
    {
        return new ReportTimeCommand(
            EmployeeId: employeeId,
            WorkDate: request.WorkDate,
            FromTime: request.FromTime,
            ToTime: request.ToTime
        );
    }

    private static Dictionary<string, Link> LinksOf(TimeEntry timeEntry, LinkFactory linkFactory)
    {
        var id = new { employeeId = timeEntry.EmployeeId, timeEntryId = timeEntry.Id };
        var links = new Dictionary<string, Link>
        {
            ["self"] = linkFactory.To(RouteNames.GetTimeEntry, id),
            [RouteNames.UpdateTimeEntry] = linkFactory.To(RouteNames.UpdateTimeEntry, id),
            [RouteNames.DeleteTimeEntry] = linkFactory.To(RouteNames.DeleteTimeEntry, id)
        };

        return links;
    }
}