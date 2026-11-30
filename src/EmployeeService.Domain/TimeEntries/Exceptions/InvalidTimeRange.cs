using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.TimeEntries.Exceptions;

public sealed class InvalidTimeRange(TimeOnly from, TimeOnly to)
    : DomainException("invalid-time-range", $"The to-time {to:HH:mm} must be later than the from-time {from:HH:mm}.");
