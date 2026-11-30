using EmployeeService.Api.Common;
using EmployeeService.Application.Common;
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

    /// <summary>
    /// A page of employees. The link to a page is built by the caller, which knows the routes.
    /// </summary>
    internal static PagedResource<EmployeeResource> ToPagedResource(PagedList<Employee> employees, DateOnly today, Func<int, string> pageUrl)
    {
        var links = new Dictionary<string, Link> { ["self"] = new(pageUrl(employees.Page), HttpMethods.Get) };
        if (employees.HasNext) links["next"] = new Link(pageUrl(employees.Page + 1), HttpMethods.Get);
        if (employees.HasPrevious) links["previous"] = new Link(pageUrl(employees.Page - 1), HttpMethods.Get);

        return new PagedResource<EmployeeResource>(
            Items: employees.Items.Select(employee => ToResource(employee, today)).ToList(),
            Page: employees.Page,
            PageSize: employees.PageSize,
            TotalCount: employees.TotalCount,
            TotalPages: employees.TotalPages)
        {
            Links = links
        };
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
