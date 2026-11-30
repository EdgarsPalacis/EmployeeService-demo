using EmployeeService.Api.Common;
using EmployeeService.Domain.Salary;

namespace EmployeeService.Api.Salary;

internal static class SalaryCalculationMapper
{
    internal static SalaryCalculationResource ToResource(SalaryCalculation calculation, LinkFactory linkFactory)
    {
        return new SalaryCalculationResource(
            Id: calculation.Id,
            Year: calculation.YearMonth.Year,
            Month: calculation.YearMonth.Month,
            Status: calculation.Status.ToString(),
            FinalizedAt: calculation.FinalizedAt,
            RevokedAt: calculation.RevokedAt,
            Total: calculation.Total.Amount,
            Lines: calculation.Lines.Select(ToLineResource).ToList())
        {
            Links = LinksOf(calculation, linkFactory)
        };
    }

    internal static CollectionResource<SalaryCalculationResource> ToCollection(IReadOnlyList<SalaryCalculation> calculations, LinkFactory linkFactory)
    {
        return new CollectionResource<SalaryCalculationResource>(calculations.Select(calculation => ToResource(calculation, linkFactory)).ToList());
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

    private static SalaryCalculationLineResource ToLineResource(SalaryCalculationLine line)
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

    /// <summary>
    /// A calculation can be revoked only while it is finalized, so the link is offered only then.
    /// </summary>
    private static Dictionary<string, Link> LinksOf(SalaryCalculation calculation, LinkFactory linkFactory)
    {
        var id = new { salaryCalculationId = calculation.Id };
        var links = new Dictionary<string, Link>
        {
            ["self"] = linkFactory.To(RouteNames.GetSalaryCalculation, id)
        };

        if (calculation.Status == SalaryCalculationStatus.Finalized)
        {
            links[RouteNames.RevokeSalaryCalculation] = linkFactory.To(RouteNames.RevokeSalaryCalculation, id);
        }

        return links;
    }
}
