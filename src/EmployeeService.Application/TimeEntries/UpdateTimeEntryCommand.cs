namespace EmployeeService.Application.TimeEntries;

public sealed record UpdateTimeEntryCommand(
    Guid EmployeeId,
    Guid TimeEntryId,
    DateOnly WorkDate,
    TimeOnly FromTime,
    TimeOnly ToTime
);
