using EmployeeService.Api.Common;
using EmployeeService.Application.Employees;
using EmployeeService.Domain.Employees;

namespace EmployeeService.Api.Employees;

internal static class EmployeeMapper
{
    internal static EmployeeResource ToResource(Employee employee, DateOnly today)
    {
        var currentPeriod = employee.EmploymentPeriods.SingleOrDefault(period => period.Covers(today));

        return new EmployeeResource(
            Id: employee.Id,
            PersonalCode: employee.PersonalCode.Value,
            FirstName: employee.FirstName,
            LastName: employee.LastName,
            Email: employee.Email.Value,
            IsCurrentlyEmployed: currentPeriod is not null,
            CurrentEmployment: currentPeriod is null ? null : ToEmploymentResource(currentPeriod, today));

    }

    internal static JoinEmployeeCommand ToCreateCommand(CreateEmployeeRequest createRequest)
    {
        return new JoinEmployeeCommand(
            PersonalCode: createRequest.PersonalCode,
            FirstName: createRequest.FirstName,
            LastName: createRequest.LastName,
            Email: createRequest.Email,
            StartDate: createRequest.StartDate,
            HourlyRate: createRequest.HourlyRate);
    }

    internal static UpdateEmployeeCommand ToUpdateCommand(UpdateEmployeeRequest updateRequest)
    {
        return new UpdateEmployeeCommand(
            FirstName: updateRequest.FirstName,
            LastName: updateRequest.LastName,
            Email: updateRequest.Email);
    }

    /// <summary>All employment periods of the employee, newest first.</summary>
    internal static CollectionResource<EmploymentPeriodResource> ToEmploymentPeriodCollection(Employee employee)
    {
        var periods = employee.EmploymentPeriods
            .OrderByDescending(period => period.StartDate)
            .Select(ToEmploymentPeriodResource)
            .ToList();

        return new CollectionResource<EmploymentPeriodResource>(periods);
    }

    private static EmploymentPeriodResource ToEmploymentPeriodResource(EmploymentPeriod period)
    {
        return new EmploymentPeriodResource(
            Id: period.Id,
            StartDate: period.StartDate,
            EndDate: period.EndDate,
            HourlyRates: period.HourlyRates
                .OrderBy(rate => rate.EffectiveFrom)
                .Select(rate => new EffectiveRateResource(rate.EffectiveFrom, rate.Rate.Value))
                .ToList());
    }

    private static CurrentEmploymentResource ToEmploymentResource(EmploymentPeriod period, DateOnly today)
    {
        return new CurrentEmploymentResource(
            Id: period.Id,
            StartDate: period.StartDate,
            EndDate: period.EndDate,
            HourlyRate: period.RateOn(today)!.Value);
    }
}
