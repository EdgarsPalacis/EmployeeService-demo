using EmployeeService.Application.Employees;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.SalaryCalculations;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.Salary;

public sealed record PreviewSalaryQuery(Guid EmployeeId, YearMonth YearMonth);

public sealed class PreviewSalaryHandler(IEmployeeRepository employeeRepository, ITimeEntryRepository timeEntryRepository)
{
    public async Task<IReadOnlyList<SalaryCalculationLine>> HandleAsync(PreviewSalaryQuery query, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetRequiredAsync(query.EmployeeId, cancellationToken);

        var timeEntries = await timeEntryRepository.ListByEmployeeAndDateRangeAsync(
            query.EmployeeId, query.YearMonth.FirstDay, query.YearMonth.LastDay, cancellationToken);

        return SalaryCalculator.Calculate(employee, timeEntries);
    }
}
