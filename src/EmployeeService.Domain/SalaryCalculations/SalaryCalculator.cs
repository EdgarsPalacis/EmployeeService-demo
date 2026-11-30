using EmployeeService.Domain.Employees;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Domain.SalaryCalculations;

public static class SalaryCalculator
{
    public static Money Total(IEnumerable<SalaryCalculationLine> lines) =>
        lines.Aggregate(Money.Zero, (sum, line) => sum + line.Amount);

    public static IReadOnlyList<SalaryCalculationLine> Calculate(Employee employee, IReadOnlyList<TimeEntry> timeEntries)
    {
        return timeEntries
            .Select(entry =>
            {
                // Every entry lies inside exactly one employment period.
                var period = employee.EmploymentPeriods.Single(p => p.Covers(entry.WorkDate));
                return (Entry: entry, PeriodId: period.Id, Rate: period.RateOn(entry.WorkDate)!);
            })
            .GroupBy(item => (item.PeriodId, item.Rate))
            .Select(group =>
            {
                var minutes = group.Sum(item => item.Entry.Minutes);
                return new SalaryCalculationLine(
                    EmployeeId: employee.Id,
                    EmploymentPeriodId: group.Key.PeriodId,
                    Rate: group.Key.Rate,
                    FirstWorkDate: group.Min(item => item.Entry.WorkDate),
                    LastWorkDate: group.Max(item => item.Entry.WorkDate),
                    Minutes: minutes,
                    Amount: new Money(minutes / 60m * group.Key.Rate.Value));
            })
            .OrderBy(salaryLine => salaryLine.FirstWorkDate)
            .ToList();
    }
}