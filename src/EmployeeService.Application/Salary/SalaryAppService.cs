using EmployeeService.Application.Common;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Salary;
using EmployeeService.Domain.Salary.Exceptions;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Application.Salary;

public sealed class SalaryAppService(
    IEmployeeRepository employeeRepository,
    ITimeEntryRepository timeEntryRepository,
    ISalaryCalculationRepository salaryCalculationRepository,
    RequestClock requestClock)
{
    public async Task<IReadOnlyList<SalaryCalculationLine>> PreviewSalaryAsync(Guid employeeId, YearMonth yearMonth, CancellationToken cancellationToken)
    {
        var employee = await employeeRepository.GetByIdAsync(employeeId, cancellationToken);
        if (employee == null) throw new EntityNotFoundException(nameof(Employee), employeeId);

        var timeEntries = await timeEntryRepository.ListByEmployeeAndDateRangeAsync(employeeId, yearMonth.FirstDay, yearMonth.LastDay, cancellationToken);
        return SalaryCalculator.Calculate(employee, timeEntries);
    }

    public async Task<IReadOnlyList<SalaryCalculation>> ListSalaryCalculationsAsync(Guid? employeeId, CancellationToken cancellationToken)
    {
        if (employeeId == null) return await salaryCalculationRepository.ListAsync(cancellationToken);

        var calculations = await salaryCalculationRepository.ListByEmployeeIdAsync(employeeId.Value, cancellationToken);

        // A line can only exist for an existing employee, so the employee is checked only when the list is empty:
        // an unknown employee is "not found", an employee who was never paid is an empty list.
        if (calculations.Count == 0 && !await employeeRepository.ExistsAsync(employeeId.Value, cancellationToken))
            throw new EntityNotFoundException(nameof(Employee), employeeId.Value);

        return calculations;
    }
    
    public async Task<SalaryCalculation> GetSalaryCalculationAsync(Guid salaryCalculationId, CancellationToken cancellationToken) =>
        await salaryCalculationRepository.GetByIdAsync(salaryCalculationId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(SalaryCalculation), salaryCalculationId);

    public async Task<SalaryCalculation> CalculateSalaryAsync(int year, int month, CancellationToken cancellationToken)
    {
        var yearMonth = new YearMonth(year, month);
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

    public async Task<SalaryCalculation> RevokeSalaryCalculationAsync(Guid salaryCalculationId, CancellationToken cancellationToken)
    {
        var calculation = await GetSalaryCalculationAsync(salaryCalculationId, cancellationToken);

        calculation.Revoke(requestClock.ScopedUtcNow);
        await salaryCalculationRepository.SaveChangesAsync(cancellationToken);

        return calculation;
    }
}