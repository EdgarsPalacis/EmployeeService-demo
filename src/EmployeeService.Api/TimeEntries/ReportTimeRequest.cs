namespace EmployeeService.Api.TimeEntries;

public sealed record ReportTimeRequest(
    DateOnly WorkDate,
    TimeOnly FromTime,
    TimeOnly ToTime
);