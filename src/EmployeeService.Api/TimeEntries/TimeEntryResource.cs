using EmployeeService.Api.Common;

namespace EmployeeService.Api.TimeEntries;

public sealed record TimeEntryResource(
    Guid Id,
    DateOnly WorkDate,
    TimeOnly FromTime,
    TimeOnly ToTime,
    int Minutes) : Resource;
