using EmployeeService.Api.Common;
using EmployeeService.Application.TimeEntries;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Api.TimeEntries;

internal static class TimeEntryMapper
{
    internal static TimeEntryResource ToResource(TimeEntry timeEntry)
    {
        return new TimeEntryResource(
            Id: timeEntry.Id,
            WorkDate: timeEntry.WorkDate,
            FromTime: timeEntry.TimeRange.From,
            ToTime: timeEntry.TimeRange.To,
            Minutes: timeEntry.TimeRange.Minutes
        );
    }
    
    internal static CollectionResource<TimeEntryResource> ToCollection(IReadOnlyList<TimeEntry> timeEntries)
    {
        return new CollectionResource<TimeEntryResource>(timeEntries.Select(ToResource).ToList());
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
}