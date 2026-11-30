using EmployeeService.Api.Common;
using EmployeeService.Application.Common;
using EmployeeService.Application.Employees;
using EmployeeService.Domain.Employees;

namespace EmployeeService.Api.Employees;

internal static class EmployeeMapper
{
    internal static EmployeeResource ToResource(Employee employee, DateOnly today, LinkFactory linkFactory)
    {
        var currentPeriod = employee.EmploymentPeriods.SingleOrDefault(period => period.Covers(today));

        return new EmployeeResource(
            Id: employee.Id,
            PersonalCode: employee.PersonalCode.Value,
            FirstName: employee.FirstName,
            LastName: employee.LastName,
            Email: employee.Email.Value,
            IsCurrentlyEmployed: currentPeriod is not null,
            CurrentEmployment: currentPeriod is null ? null : ToEmploymentResource(currentPeriod, today))
        {
            Links = LinksOf(employee, today, linkFactory)
        };
    }

    /// <summary>
    /// What a client can do with this employee right now. A link is present only while its operation
    /// can succeed, and each condition asks the same domain question the operation itself asks.
    /// </summary>
    private static Dictionary<string, Link> LinksOf(Employee employee, DateOnly today, LinkFactory linkFactory)
    {
        var id = new { employeeId = employee.Id };
        var links = new Dictionary<string, Link>
        {
            ["self"] = linkFactory.To(RouteNames.GetEmployee, id),
            [RouteNames.UpdateEmployee] = linkFactory.To(RouteNames.UpdateEmployee, id),
            [RouteNames.ListEmploymentPeriods] = linkFactory.To(RouteNames.ListEmploymentPeriods, id),
            [RouteNames.ListTimeEntries] = linkFactory.To(RouteNames.ListTimeEntries, id),
            [RouteNames.PreviewSalary] = linkFactory.To(RouteNames.PreviewSalary, id),
            [RouteNames.ListEmployeeSalaryCalculations] = linkFactory.To(RouteNames.ListEmployeeSalaryCalculations, id)
        };

        if (employee.HasOpenPeriod)
        {
            links[RouteNames.LeaveEmployee] = linkFactory.To(RouteNames.LeaveEmployee, id);
            links[RouteNames.ChangeRate] = linkFactory.To(RouteNames.ChangeRate, id);
        }
        else
        {
            links[RouteNames.UndoLeave] = linkFactory.To(RouteNames.UndoLeave, id);
            links[RouteNames.RejoinEmployee] = linkFactory.To(RouteNames.RejoinEmployee, id);
        }

        if (employee.IsEmployedOn(today))
        {
            links[RouteNames.ReportTime] = linkFactory.To(RouteNames.ReportTime, id);
        }

        return links;
    }

    /// <summary>
    /// A page of employees, with links to this page and, when they exist, to the next and the previous one.
    /// </summary>
    internal static PagedResource<EmployeeResource> ToPagedResource(PagedList<Employee> employees, DateOnly today, LinkFactory linkFactory)
    {
        Link PageLink(int page) => linkFactory.To(RouteNames.ListEmployees, new { page, pageSize = employees.PageSize });

        var links = new Dictionary<string, Link> { ["self"] = PageLink(employees.Page) };
        if (employees.HasNext) links["next"] = PageLink(employees.Page + 1);
        if (employees.HasPrevious) links["previous"] = PageLink(employees.Page - 1);

        return new PagedResource<EmployeeResource>(
            Items: employees.Items.Select(employee => ToResource(employee, today, linkFactory)).ToList(),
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
