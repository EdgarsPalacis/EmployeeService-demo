using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.TimeEntries.Exceptions;

public sealed class TimeEntryInFutureException(DateOnly date)
    : DomainException("time-entry-in-future", $"Time entry cannot be in the future {date:yyyy-MM-dd}");
