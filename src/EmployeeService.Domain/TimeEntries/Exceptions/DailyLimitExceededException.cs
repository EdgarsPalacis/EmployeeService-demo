using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.TimeEntries.Exceptions;

public sealed class DailyLimitExceededException(int maxMinutesPerDay)
    : DomainException("time-entry-daily-limit-exceeded", $"Time entry cannot exceed daily limit of {maxMinutesPerDay} minutes");
