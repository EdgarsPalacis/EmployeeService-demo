using EmployeeService.Api.Common;
using EmployeeService.Domain.Salary;

namespace EmployeeService.Api.Salary;

internal static class SalaryMapper
{
    internal static SalaryCalculationResource ToResource(SalaryCalculation calculation)
    {
        return new SalaryCalculationResource(
            Id: calculation.Id,
            Year: calculation.YearMonth.Year,
            Month: calculation.YearMonth.Month,
            Status: calculation.Status.ToString(),
            FinalizedAt: calculation.FinalizedAt,
            RevokedAt: calculation.RevokedAt,
            Total: calculation.Total.Amount,
            Lines: calculation.Lines.Select(ToLineResource).ToList());
    }

    internal static CollectionResource<SalaryCalculationResource> ToCollection(IReadOnlyList<SalaryCalculation> calculations)
    {
        return new CollectionResource<SalaryCalculationResource>(calculations.Select(ToResource).ToList());
    }

    /// <summary>
    /// The calculations as one employee sees them: each reduced to that employee's lines,
    /// with their sum as the total. Lines of other employees are left out.
    /// </summary>
    internal static CollectionResource<EmployeeSalaryCalculationResource> ToEmployeeCollection(Guid employeeId, IReadOnlyList<SalaryCalculation> calculations)
    {
        return new CollectionResource<EmployeeSalaryCalculationResource>(
            calculations.Select(calculation => ToEmployeeResource(employeeId, calculation)).ToList());
    }

    private static EmployeeSalaryCalculationResource ToEmployeeResource(Guid employeeId, SalaryCalculation calculation)
    {
        var lines = calculation.Lines.Where(line => line.EmployeeId == employeeId).ToList();

        return new EmployeeSalaryCalculationResource(
            SalaryCalculationId: calculation.Id,
            Year: calculation.YearMonth.Year,
            Month: calculation.YearMonth.Month,
            Status: calculation.Status.ToString(),
            FinalizedAt: calculation.FinalizedAt,
            RevokedAt: calculation.RevokedAt,
            Total: SalaryCalculator.Total(lines).Amount,
            Lines: lines.Select(ToLineResource).ToList());
    }

    internal static SalaryPreviewResource ToPreviewResource(Guid employeeId, YearMonth yearMonth, IReadOnlyList<SalaryCalculationLine> lines)
    {
        return new SalaryPreviewResource(
            EmployeeId: employeeId,
            Year: yearMonth.Year,
            Month: yearMonth.Month,
            Total: SalaryCalculator.Total(lines).Amount,
            Lines: lines.Select(ToLineResource).ToList());
    }

    internal static SalaryCalculationLineResource ToLineResource(SalaryCalculationLine line)
    {
        return new SalaryCalculationLineResource(
            EmployeeId: line.EmployeeId,
            EmploymentPeriodId: line.EmploymentPeriodId,
            HourlyRate: line.Rate.Value,
            FirstWorkDate: line.FirstWorkDate,
            LastWorkDate: line.LastWorkDate,
            Minutes: line.Minutes,
            Amount: line.Amount.Amount);
    }
}
