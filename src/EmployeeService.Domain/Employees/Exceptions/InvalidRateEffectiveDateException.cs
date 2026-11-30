using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class InvalidRateEffectiveDateException : DomainException
{
    private InvalidRateEffectiveDateException(string message) : base("invalid-rate-effective-date", message) {}

    public static InvalidRateEffectiveDateException PeriodHasEndDate() =>
        new("The rate can be changed only on a period that has no end date.");

    public static InvalidRateEffectiveDateException NotAfterLatestRate(DateOnly latestRateDate) =>
        new($"A new rate must take effect after {latestRateDate:yyyy-MM-dd}, the date of the latest rate.");

    public static InvalidRateEffectiveDateException NotAfterFinalizedMonth(DateOnly lastFinalizedDay) =>
        new($"A new rate must take effect after {lastFinalizedDay:yyyy-MM-dd}, the last day with a finalized salary. Revoke the salary calculation first.");
}
