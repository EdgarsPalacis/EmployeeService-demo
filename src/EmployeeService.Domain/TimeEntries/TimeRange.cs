using System.Globalization;
using EmployeeService.Domain.TimeEntries.Exceptions;

namespace EmployeeService.Domain.TimeEntries;

/// <summary>
/// A stretch of time within one day, in whole minutes, with the end later than the start.
/// A range cannot cross midnight; a night shift is two ranges on two days.
/// </summary>
public sealed record TimeRange
{
    public TimeRange(TimeOnly from, TimeOnly to)
    {
        if (!IsWholeMinute(from)) throw new ArgumentException("The from-time must be a whole minute.", nameof(from));
        if (!IsWholeMinute(to)) throw new ArgumentException("The to-time must be a whole minute.", nameof(to));
        if (to <= from) throw new InvalidTimeRangeException(from, to);
        From = from;
        To = to;
    }

    public TimeOnly From { get; }
    public TimeOnly To { get; }

    public int Minutes => (int)(To - From).TotalMinutes;

    public bool Overlaps(TimeRange other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return From < other.To && other.From < To;
    }

    public override string ToString() => $"{From.ToString("HH:mm", CultureInfo.InvariantCulture)} to {To.ToString("HH:mm", CultureInfo.InvariantCulture)}";

    private static bool IsWholeMinute(TimeOnly time) => time.Ticks % TimeSpan.TicksPerMinute == 0;
}
