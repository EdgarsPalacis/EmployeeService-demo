namespace EmployeeService.Api.TimeEntries;

public sealed record UpdateTimeEntryRequest(
    DateOnly WorkDate,
    TimeOnly FromTime,
    TimeOnly ToTime
);
