using EmployeeService.Application.Common;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.SalaryCalculations;
using EmployeeService.Domain.SalaryCalculations.Exceptions;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.Salary;

public sealed record CalculateSalaryCommand(int Year, int Month);

public sealed class CalculateSalaryHandler(
    IEmployeeRepository employeeRepository,
    ITimeEntryRepository timeEntryRepository,
    ISalaryCalculationRepository salaryCalculationRepository,
    RequestClock requestClock)
{
    public async Task<SalaryCalculation> HandleAsync(CalculateSalaryCommand command, CancellationToken cancellationToken)
    {
        var yearMonth = new YearMonth(command.Year, command.Month);
        SalaryCalculation.EnsureMonthHasEnded(yearMonth, requestClock.Today);
        if (await salaryCalculationRepository.FinalizedExistsAsync(yearMonth, cancellationToken))
            throw new SalaryCalculationAlreadyExistsException(yearMonth);

        var timeEntries = await timeEntryRepository.ListByDateRangeAsync(yearMonth.FirstDay, yearMonth.LastDay, cancellationToken);
        var employeeIds = timeEntries.Select(e => e.EmployeeId).Distinct().ToList();
        var employees = await employeeRepository.ListByIdsAsync(employeeIds, cancellationToken);

        var entriesByEmployee = timeEntries.ToLookup(e => e.EmployeeId);
        var salaryLines = employees
            .SelectMany(e => SalaryCalculator.Calculate(e, entriesByEmployee[e.Id].ToList())).ToList();

        var salaryCalculation = SalaryCalculation.Finalize(yearMonth, salaryLines, requestClock.Today, requestClock.ScopedUtcNow);
        salaryCalculationRepository.Add(salaryCalculation);
        await salaryCalculationRepository.SaveChangesAsync(cancellationToken);

        return salaryCalculation;
    }
}
