using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class InvalidRateEffectiveDate : DomainException
{
    private InvalidRateEffectiveDate(string message) : base("invalid-rate-effective-date", message) {}

    public static InvalidRateEffectiveDate PeriodHasEndDate() =>
        new("The rate can be changed only on a period that has no end date.");

    public static InvalidRateEffectiveDate NotAfterLatestRate(DateOnly latestRateDate) =>
        new($"A new rate must take effect after {latestRateDate:yyyy-MM-dd}, the date of the latest rate.");
}
