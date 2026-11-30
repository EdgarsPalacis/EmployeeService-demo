using EmployeeService.Api.Common;
using EmployeeService.Api.ErrorHandling;
using EmployeeService.Application.TimeEntries;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeService.Api.TimeEntries;

[ApiController]
[Route("api/v1/employees/{employeeId:guid}/time-entries")]
public sealed class TimeEntriesController(LinkFactory linkFactory) : ControllerBase
{
    [HttpGet(Name = RouteNames.ListTimeEntries)]
    [EndpointSummary("Returns the time entries of the employee.")]
    [EndpointDescription("Returns all time entries of the employee, oldest first, and within one day by from-time.")]
    [ProducesResponseType<CollectionResource<TimeEntryResource>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    public async Task<ActionResult<CollectionResource<TimeEntryResource>>> ListTimeEntries(Guid employeeId, [FromServices] ListTimeEntriesHandler handler, CancellationToken cancellationToken)
    {
        var timeEntries = await handler.HandleAsync(new ListTimeEntriesQuery(employeeId), cancellationToken);

        return Ok(TimeEntryMapper.ToCollection(timeEntries, linkFactory));
    }

    [HttpGet("{timeEntryId:guid}", Name = RouteNames.GetTimeEntry)]
    [EndpointSummary("Returns one time entry of the employee.")]
    [EndpointDescription("Returns the work date, the from-time and the to-time of the entry, and its length in minutes. Answers 404 if the entry does not exist or belongs to another employee.")]
    [ProducesResponseType<TimeEntryResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    public async Task<ActionResult<TimeEntryResource>> GetTimeEntry(Guid employeeId, Guid timeEntryId, [FromServices] GetTimeEntryHandler handler, CancellationToken cancellationToken)
    {
        var timeEntry = await handler.HandleAsync(new GetTimeEntryQuery(employeeId, timeEntryId), cancellationToken);

        return Ok(TimeEntryMapper.ToResource(timeEntry, linkFactory));
    }

    [HttpPost(Name = RouteNames.ReportTime)]
    [EndpointSummary("Reports time the employee has worked.")]
    [EndpointDescription("Creates a time entry for one day, from the from-time to the to-time. Times are whole minutes, written as HH:mm (for example 09:30), and the to-time must be later than the from-time; an entry cannot cross midnight. Refused with 409 if the work date is in the future, if the employee is not employed on that date, if the entry overlaps another entry of the same day, if the day's total would exceed the daily limit, or if the salary of that month is finalized.")]
    [ProducesResponseType<TimeEntryResource>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<TimeEntryResource>> ReportTime(Guid employeeId, ReportTimeRequest request, [FromServices] ReportTimeHandler handler, CancellationToken cancellationToken)
    {
        var timeEntry = await handler.HandleAsync(TimeEntryMapper.ToReportTimeCommand(employeeId, request), cancellationToken);

        return CreatedAtRoute(RouteNames.GetTimeEntry, new { employeeId, timeEntryId = timeEntry.Id }, TimeEntryMapper.ToResource(timeEntry, linkFactory));
    }

    [HttpPut("{timeEntryId:guid}", Name = RouteNames.UpdateTimeEntry)]
    [EndpointSummary("Updates a time entry.")]
    [EndpointDescription("Replaces the work date, the from-time and the to-time of the entry, so all three are sent on every update. The corrected entry must pass the same rules as a new one, checked against the employee's other entries of that day: refused with 409 if the work date is in the future, if the employee is not employed on that date, if the entry would overlap another entry, if the day's total would exceed the daily limit, or if the salary of the entry's month or of the new month is finalized.")]
    [ProducesResponseType<TimeEntryResource>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<ActionResult<TimeEntryResource>> UpdateTimeEntry(Guid employeeId, Guid timeEntryId, UpdateTimeEntryRequest request, [FromServices] UpdateTimeEntryHandler handler, CancellationToken cancellationToken)
    {
        var timeEntry = await handler.HandleAsync(TimeEntryMapper.ToUpdateCommand(employeeId, timeEntryId, request), cancellationToken);

        return Ok(TimeEntryMapper.ToResource(timeEntry, linkFactory));
    }

    [HttpDelete("{timeEntryId:guid}", Name = RouteNames.DeleteTimeEntry)]
    [EndpointSummary("Deletes a time entry.")]
    [EndpointDescription("Removes the entry for good; the time it covered can be reported again. Answers 404 if the entry does not exist or belongs to another employee. Refused with 409 if the salary of the entry's month is finalized.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound, ProblemCodes.ContentType)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict, ProblemCodes.ContentType)]
    public async Task<IActionResult> DeleteTimeEntry(Guid employeeId, Guid timeEntryId, [FromServices] DeleteTimeEntryHandler handler, CancellationToken cancellationToken)
    {
        await handler.HandleAsync(new DeleteTimeEntryCommand(employeeId, timeEntryId), cancellationToken);

        return NoContent();
    }
}