using EmployeeService.Domain.Employees.Exceptions;

namespace EmployeeService.Domain.Employees;

public sealed class EmploymentPeriod
{
    private readonly List<EffectiveRate> _rates = [];

    private EmploymentPeriod() {}

    internal EmploymentPeriod(DateOnly startDate, HourlyRate rate)
    {
        Id = Guid.CreateVersion7();
        StartDate = startDate;
        _rates.Add(new EffectiveRate(startDate, rate));
    }

    public Guid Id { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly? EndDate { get; private set; }

    public IReadOnlyCollection<EffectiveRate> EffectiveRates => _rates;

    /// <summary>A period is open while it has no end date, even if it has not started yet.</summary>
    public bool IsOpen => EndDate is null;

    public bool Covers(DateOnly date) => date >= StartDate && (EndDate is null || date <= EndDate);

    /// <summary>The rate in force on the given date, or null if the date is before the period starts.</summary>
    public HourlyRate? RateOn(DateOnly date) 
        => _rates.Where(r => r.EffectiveFrom <= date).MaxBy(r => r.EffectiveFrom)?.Rate;

    internal void SetEndDate(DateOnly endDate)
    {
        if (endDate < StartDate)
        {
            throw InvalidEmploymentEndDateException.BeforeStartDate(endDate, StartDate);
        }

        EndDate = endDate;

        // A rate scheduled to start after the end date never applied to any work.
        _rates.RemoveAll(r => r.EffectiveFrom > endDate);
    }

    internal void Reopen() => EndDate = null;

    internal void ChangeRate(DateOnly effectiveFrom, HourlyRate rate)
    {
        if (!IsOpen)
        {
            throw InvalidRateEffectiveDateException.PeriodHasEndDate();
        }

        var latest = _rates.Max(r => r.EffectiveFrom);
        if (effectiveFrom <= latest)
        {
            throw InvalidRateEffectiveDateException.NotAfterLatestRate(latest);
        }

        _rates.Add(new EffectiveRate(effectiveFrom, rate));
    }
}
