using System.ComponentModel.DataAnnotations;
using EmployeeService.Api.Common;
using EmployeeService.Api.ErrorHandling;
using EmployeeService.Api.Salary;
using EmployeeService.Application.Common;
using EmployeeService.Application.Employees;
using EmployeeService.Application.Salary;
using EmployeeService.Domain.SalaryCalculations;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeService.Api.Employees;

[ApiController]
[Route("api/v1/employees")]
public sealed class EmployeesController(
    RequestClock requestClock,
    LinkFactory linkFactory) : ControllerBase
{
    [HttpGet(Name = RouteNames.ListEmployees)]
    [EndpointSummary("Returns the employees, one page at a time.")]
    [EndpointDescription("Returns all employees, current and former, ordered by last name and first name. The page number starts at 1; the page size is 20 unless given, and at most 100. The response holds the items, the total count and the number of pages, and links to this page and, when they exist, to the next and the previous page.")]
    [ProducesResponseType<PagedResource<EmployeeResource>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    public async Task<ActionResult<PagedResource<EmployeeResource>>> ListEmployees(
        [FromServices] ListEmployeesHandler handler,
        [Range(1, int.MaxValue)] int page = 1,
        [Range(1, PagedList<object>.MaxPageSize)] int pageSize = PagedList<object>.DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        var employees = await handler.HandleAsync(new ListEmployeesQuery(page, pageSize), cancellationToken);

        return Ok(EmployeeMapper.ToPagedResource(employees, requestClock.Today, linkFactory));
    }

    [HttpGet("{employeeId:guid}", Name = RouteNames.GetEmployee)]
    [EndpointSummary("Returns one employee.")]
    [EndpointDescription("Returns the employee's details and, if the employee is employed today, the current employment period with the hourly rate in force today.")]
    [ProducesResponseType<EmployeeResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    public async Task<ActionResult<EmployeeResource>> GetEmployee(Guid employeeId, [FromServices] GetEmployeeHandler handler, CancellationToken cancellationToken)
    {
        var employee = await handler.HandleAsync(new GetEmployeeQuery(employeeId), cancellationToken);

        return Ok(EmployeeMapper.ToResource(employee, requestClock.Today, linkFactory));
    }

    [HttpPost(Name = RouteNames.CreateEmployee)]
    [EndpointSummary("Registers a new employee who joins the company.")]
    [EndpointDescription("Creates the employee together with the first employment period. The start date may be in the future. The personal code and the email must not belong to another employee. If the personal code is already registered, the person has worked here before: the 409 response links to the existing employee, who can be re-joined.")]
    [ProducesResponseType<EmployeeResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<EmployeeResource>> CreateEmployee(CreateEmployeeRequest request, [FromServices] JoinEmployeeHandler handler, CancellationToken cancellationToken)
    {
        var employee = await handler.HandleAsync(EmployeeMapper.ToCreateCommand(request), cancellationToken);

        return CreatedAtRoute(RouteNames.GetEmployee, new { employeeId = employee.Id }, EmployeeMapper.ToResource(employee, requestClock.Today, linkFactory));
    }

    [HttpPut("{employeeId:guid}", Name = RouteNames.UpdateEmployee)]
    [EndpointSummary("Changes the employee's names and email.")]
    [EndpointDescription("Replaces the first name, the last name and the email, so all three are sent on every update. The personal code identifies the person and cannot be changed. The email must not belong to another employee.")]
    [ProducesResponseType<EmployeeResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<EmployeeResource>> UpdateEmployee(Guid employeeId, UpdateEmployeeRequest request, [FromServices] UpdateEmployeeHandler handler, CancellationToken cancellationToken)
    {
        var employee = await handler.HandleAsync(EmployeeMapper.ToUpdateCommand(employeeId, request), cancellationToken);

        return Ok(EmployeeMapper.ToResource(employee, requestClock.Today, linkFactory));
    }

    [HttpPost("{employeeId:guid}/termination", Name = RouteNames.LeaveEmployee)]
    [EndpointSummary("Registers that the employee leaves the company.")]
    [EndpointDescription("Ends the open employment period on the given date, the last day of employment. The date may be in the future, but not before the period's start date and not before the last day the employee has reported time for. Hourly rates scheduled to start after the end date are removed. Refused with 409 if the employee has no open employment period.")]
    [ProducesResponseType<EmployeeResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<EmployeeResource>> LeaveEmployee(Guid employeeId, EndEmploymentRequest request, [FromServices] LeaveEmployeeHandler handler, CancellationToken cancellationToken)
    {
        var employee = await handler.HandleAsync(new LeaveEmployeeCommand(employeeId, request.EndDate), cancellationToken);

        return Ok(EmployeeMapper.ToResource(employee, requestClock.Today, linkFactory));
    }

    [HttpDelete("{employeeId:guid}/termination", Name = RouteNames.UndoLeave)]
    [EndpointSummary("Withdraws a registered leave.")]
    [EndpointDescription("Clears the end date of the latest employment period, so the employee is employed as if the leave had never been registered. Refused with 409 if the employee has an open employment period, because then there is no leave to undo.")]
    [ProducesResponseType<EmployeeResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<EmployeeResource>> UndoLeave(Guid employeeId, [FromServices] UndoLeaveHandler handler, CancellationToken cancellationToken)
    {
        var employee = await handler.HandleAsync(new UndoLeaveCommand(employeeId), cancellationToken);

        return Ok(EmployeeMapper.ToResource(employee, requestClock.Today, linkFactory));
    }

    [HttpPost("{employeeId:guid}/employment-periods", Name = RouteNames.RejoinEmployee)]
    [EndpointSummary("Registers that a former employee joins the company again.")]
    [EndpointDescription("Starts a new employment period with its own hourly rate. Earlier periods stay in the history unchanged. The start date must be after the end date of the previous period and may be in the future. Refused with 409 if the employee still has an open employment period.")]
    [ProducesResponseType<EmployeeResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<EmployeeResource>> RejoinEmployee(Guid employeeId, RejoinEmployeeRequest request, [FromServices] RejoinEmployeeHandler handler, CancellationToken cancellationToken)
    {
        var employee = await handler.HandleAsync(new RejoinEmployeeCommand(employeeId, request.StartDate, request.HourlyRate), cancellationToken);

        return CreatedAtRoute(RouteNames.ListEmploymentPeriods, new { employeeId = employee.Id }, EmployeeMapper.ToResource(employee, requestClock.Today, linkFactory));
    }

    [HttpPost("{employeeId:guid}/hourly-rate", Name = RouteNames.ChangeRate)]
    [EndpointSummary("Changes the employee's hourly rate from a given date.")]
    [EndpointDescription("Adds a rate to the open employment period, in force from the effective date. Earlier rates stay in the history, so work before that date keeps its rate. The effective date must be later than the period's latest rate and later than the last month with a finalized salary, and may be in the future. Refused with 409 if the employee has no open employment period.")]
    [ProducesResponseType<EmployeeResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<EmployeeResource>> ChangeHourlyRate(Guid employeeId, ChangeRateRequest request, [FromServices] ChangeRateHandler handler, CancellationToken cancellationToken)
    {
        var employee = await handler.HandleAsync(new ChangeRateCommand(employeeId, request.EffectiveFrom, request.HourlyRate), cancellationToken);

        return Ok(EmployeeMapper.ToResource(employee, requestClock.Today, linkFactory));
    }

    [HttpGet("{employeeId:guid}/employment-periods", Name = RouteNames.ListEmploymentPeriods)]
    [EndpointSummary("Returns the employee's employment history.")]
    [EndpointDescription("Returns all employment periods, newest first. Each period has its start date, its end date if there is one, and every hourly rate with the date it took effect, oldest first.")]
    [ProducesResponseType<CollectionResource<EmploymentPeriodResource>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    public async Task<ActionResult<CollectionResource<EmploymentPeriodResource>>> ListEmploymentPeriods(Guid employeeId, [FromServices] GetEmployeeHandler handler, CancellationToken cancellationToken)
    {
        var employee = await handler.HandleAsync(new GetEmployeeQuery(employeeId), cancellationToken);

        return Ok(EmployeeMapper.ToEmploymentPeriodCollection(employee));
    }

    [HttpGet("{employeeId:guid}/salary-preview", Name = RouteNames.PreviewSalary)]
    [EndpointSummary("Previews the salary of one employee for one month.")]
    [EndpointDescription("Calculates what the employee would be paid for the given year and month from the time reported so far, with the same calculation as calculateSalary: one line per employment period and hourly rate, and the total. It is read-only: nothing is stored and the month is not locked, so it can be asked for any month, including the current one.")]
    [ProducesResponseType<SalaryPreviewResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    public async Task<ActionResult<SalaryPreviewResource>> PreviewSalary(Guid employeeId, [Range(1, 9999)] int year, [Range(1, 12)] int month, [FromServices] PreviewSalaryHandler handler, CancellationToken cancellationToken)
    {
        var yearMonth = new YearMonth(year, month);
        var lines = await handler.HandleAsync(new PreviewSalaryQuery(employeeId, yearMonth), cancellationToken);

        return Ok(SalaryCalculationMapper.ToPreviewResource(employeeId, yearMonth, lines));
    }

    [HttpGet("{employeeId:guid}/salary-calculations", Name = RouteNames.ListEmployeeSalaryCalculations)]
    [EndpointSummary("Returns the salary calculations of one employee.")]
    [EndpointDescription("Returns every salary calculation that includes the employee, finalized and revoked, newest month first. Each item holds only this employee's lines and their sum; the lines of other employees are not shown.")]
    [ProducesResponseType<CollectionResource<EmployeeSalaryCalculationResource>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    public async Task<ActionResult<CollectionResource<EmployeeSalaryCalculationResource>>> ListEmployeeSalaryCalculations(Guid employeeId, [FromServices] ListEmployeeSalaryCalculationsHandler handler, CancellationToken cancellationToken)
    {
        var calculations = await handler.HandleAsync(new ListEmployeeSalaryCalculationsQuery(employeeId), cancellationToken);

        return Ok(SalaryCalculationMapper.ToEmployeeCollection(employeeId, calculations));
    }
}
