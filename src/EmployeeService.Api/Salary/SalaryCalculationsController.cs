using EmployeeService.Api.Common;
using EmployeeService.Api.ErrorHandling;
using EmployeeService.Application.Salary;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeService.Api.Salary;

[ApiController]
[Route("api/v1/salary-calculations")]
public sealed class SalaryCalculationsController(LinkFactory linkFactory) : ControllerBase{
    [HttpGet("{salaryCalculationId:guid}", Name = RouteNames.GetSalaryCalculation)]
    [EndpointSummary("Returns one salary calculation.")]
    [EndpointDescription("Returns the calculation of one month with its status, all its lines and the total. A line covers one employee, one employment period and one hourly rate. Revoked calculations stay readable.")]
    [ProducesResponseType<SalaryCalculationResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    public async Task<ActionResult<SalaryCalculationResource>> GetSalaryCalculation(Guid salaryCalculationId, [FromServices] GetSalaryCalculationHandler handler, CancellationToken cancellationToken)
    {
        var calculation = await handler.HandleAsync(new GetSalaryCalculationQuery(salaryCalculationId), cancellationToken);

        return Ok(SalaryCalculationMapper.ToResource(calculation, linkFactory));
    }

    [HttpPost(Name = RouteNames.CalculateSalary)]
    [EndpointSummary("Calculates the salary of all employees for one month.")]
    [EndpointDescription("Creates a finalized salary calculation for a calendar month, covering every employee who reported time in it. Each line amount is the minutes worked, divided by 60, times the hourly rate in force, rounded to 2 places; the total is the sum of the lines. A month without time entries gives a calculation with no lines. Refused with 409 if the month has not ended yet, or if it already has a finalized calculation.")]
    [ProducesResponseType<SalaryCalculationResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<SalaryCalculationResource>> CalculateSalary(CalculateSalaryRequest request, [FromServices] CalculateSalaryHandler handler, CancellationToken cancellationToken)
    {
        var calculation = await handler.HandleAsync(new CalculateSalaryCommand(request.Year, request.Month), cancellationToken);

        return CreatedAtRoute(RouteNames.GetSalaryCalculation, new { salaryCalculationId = calculation.Id }, SalaryCalculationMapper.ToResource(calculation, linkFactory));
    }

    [HttpGet(Name = RouteNames.ListSalaryCalculations)]
    [EndpointSummary("Returns all salary calculations.")]
    [EndpointDescription("Returns every salary calculation, finalized and revoked, newest month first, each with its lines and total.")]
    [ProducesResponseType<CollectionResource<SalaryCalculationResource>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<CollectionResource<SalaryCalculationResource>>> ListSalaryCalculations([FromServices] ListSalaryCalculationsHandler handler, CancellationToken cancellationToken)
    {
        var calculations = await handler.HandleAsync(new ListSalaryCalculationsQuery(), cancellationToken);

        return Ok(SalaryCalculationMapper.ToCollection(calculations, linkFactory));
    }

    [HttpPost("{salaryCalculationId:guid}/revocation", Name = RouteNames.RevokeSalaryCalculation)]
    [EndpointSummary("Revokes a salary calculation.")]
    [EndpointDescription("Marks the calculation as revoked and reopens its month, so the month can be corrected and calculated again. The revoked calculation stays readable. Refused with 409 if the calculation is already revoked.")]
    [ProducesResponseType<SalaryCalculationResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<SalaryCalculationResource>> RevokeSalaryCalculation(Guid salaryCalculationId, [FromServices] RevokeSalaryCalculationHandler handler, CancellationToken cancellationToken)
    {
        var calculation = await handler.HandleAsync(new RevokeSalaryCalculationCommand(salaryCalculationId), cancellationToken);

        return Ok(SalaryCalculationMapper.ToResource(calculation, linkFactory));
    }
}
