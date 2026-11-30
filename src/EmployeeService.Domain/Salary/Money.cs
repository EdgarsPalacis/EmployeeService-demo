using System.Globalization;

namespace EmployeeService.Domain.Salary;

/// <summary>
/// A non-negative amount in the single currency of the service, always held with 2 decimal places.
/// Rounding is half away from zero, the rule stated in the design.
/// </summary>
public sealed record Money
{
    public Money(decimal amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "An amount cannot be negative.");
        Amount = decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    public static Money Zero { get; } = new(0m);

    public decimal Amount { get; }

    public static Money operator +(Money left, Money right) => new(left.Amount + right.Amount);

    public override string ToString() => Amount.ToString("0.00", CultureInfo.InvariantCulture);
}
