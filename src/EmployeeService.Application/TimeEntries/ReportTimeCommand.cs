namespace EmployeeService.Application.TimeEntries;

public sealed record ReportTimeCommand(
    Guid EmployeeId,
    DateOnly WorkDate,
    TimeOnly FromTime,
    TimeOnly ToTime
);