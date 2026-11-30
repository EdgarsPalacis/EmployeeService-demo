using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.TimeEntries.Exceptions;

public sealed class TimeEntryOverlapException(TimeRange timeRange)
    : DomainException("time-entry-overlap",  $"The time entry overlaps another entry on that day ({timeRange}).");