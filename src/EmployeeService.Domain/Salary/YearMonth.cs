namespace EmployeeService.Domain.Salary;

/// <summary>
/// A calendar month of a given year: the period a salary calculation covers and locks.
/// </summary>
public sealed record YearMonth
{
    public YearMonth(int year, int month)
    {
        if (year is < 1 or > 9999) throw new ArgumentOutOfRangeException(nameof(year), "Year must be between 1 and 9999.");
        if (month is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(month), "Month must be between 1 and 12.");
        Year = year;
        Month = month;
    }

    public int Year { get; }
    public int Month { get; }

    public DateOnly FirstDay => new(Year, Month, 1);
    public DateOnly LastDay => new(Year, Month, DateTime.DaysInMonth(Year, Month));

    public static YearMonth Of(DateOnly date) => new(date.Year, date.Month);

    public bool Contains(DateOnly date) => date.Year == Year && date.Month == Month;

    /// <summary>True when the whole month lies before the given day.</summary>
    public bool HasEndedBy(DateOnly today) => LastDay < today;

    public override string ToString() => $"{Year:D4}-{Month:D2}";
}
