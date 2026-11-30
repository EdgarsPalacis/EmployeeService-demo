namespace EmployeeService.Domain.Employees;

public sealed record EffectiveRate
{
    internal EffectiveRate(DateOnly effectiveFrom, HourlyRate rate)
    {
        ArgumentNullException.ThrowIfNull(rate);

        EffectiveFrom = effectiveFrom;
        Rate = rate;
    }

    public DateOnly EffectiveFrom { get; }

    public HourlyRate Rate { get; }
}