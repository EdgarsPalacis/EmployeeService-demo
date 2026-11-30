using EmployeeService.Domain.Employees.Exceptions;
using EmployeeService.Domain.SalaryCalculations;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Domain.Employees;

public sealed class EmploymentService(ITimeEntryRepository timeEntryRepository, ISalaryCalculationRepository salaryCalculationRepository)
{
    public async Task EnsureLeaveIsAllowedAsync(Employee employee, DateOnly endDate, CancellationToken cancellationToken)
    {
        // Without an open period there is nothing to end; Employee.Leave reports that.
        var hasOpenPeriod = employee.EmploymentPeriods.Any(period => period.IsOpen);
        if (!hasOpenPeriod) return;

        var lastWorkDate = await timeEntryRepository.FindLatestWorkDateAsync(employee.Id, cancellationToken);
        if (lastWorkDate is not null && endDate < lastWorkDate)
        {
            throw InvalidEmploymentEndDateException.BeforeLastTimeEntry(endDate, lastWorkDate.Value);
        }
    }

    public async Task EnsureRateChangeIsAllowedAsync(DateOnly effectiveFrom, CancellationToken cancellationToken)
    {
        // A rate applies from its effective date onwards, so it must start after the last finalized month.
        var latestFinalizedMonth = await salaryCalculationRepository.FindLatestFinalizedMonthAsync(cancellationToken);
        if (latestFinalizedMonth is not null && effectiveFrom <= latestFinalizedMonth.LastDay)
        {
            throw InvalidRateEffectiveDateException.NotAfterFinalizedMonth(latestFinalizedMonth.LastDay);
        }
    }
}
