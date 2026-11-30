namespace EmployeeService.Application.Common;

public sealed class RequestClock(TimeProvider timeProvider)
{
    public DateTimeOffset ScopedUtcNow { get; } = timeProvider.GetUtcNow();

    public DateTimeOffset ScopedNow => TimeZoneInfo.ConvertTime(ScopedUtcNow, timeProvider.LocalTimeZone);

    public DateOnly Today => DateOnly.FromDateTime(ScopedNow.DateTime);
}