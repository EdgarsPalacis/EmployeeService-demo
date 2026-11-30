using System.Globalization;

namespace EmployeeService.Domain.Employees;

public sealed record HourlyRate
{
    public HourlyRate(decimal value)
    {
        if (value <= 0) throw new ArgumentOutOfRangeException(nameof(value), "Hourly rate must be greater than zero.");
        Value = value;
    }

    public decimal Value { get; }

    public override string ToString() => Value.ToString("0.00", CultureInfo.InvariantCulture);
}