using EmployeeService.Api.Common;
using EmployeeService.Application.Common;
using EmployeeService.Domain.Common;
using EmployeeService.Domain.Employees.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeService.Api.ErrorHandling;

/// <summary>
/// The one place where exceptions become HTTP responses.
/// A business rule refusal is 409, a missing entity is 404, malformed input is 400.
/// Anything else is left to the framework, which answers 500 without internal detail.
/// </summary>
internal sealed class ApiExceptionHandler(LinkGenerator linkGenerator) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            DomainException domainException => FromDomainException(httpContext, domainException),
            EntityNotFoundException => Create(StatusCodes.Status404NotFound, ProblemCodes.NotFound, exception.Message),
            // Value objects reject malformed input with ArgumentException.
            // Request validation should catch it first; this is the second line of defence.
            ArgumentException => Create(StatusCodes.Status400BadRequest, ProblemCodes.Validation, exception.Message),
            _ => null
        };

        if (problem is null) return false;

        ProblemCodes.ApplyConventions(httpContext, problem);

        // The response is written here directly, not through IProblemDetailsService.
        // For controller endpoints that service rebuilds the problem from its standard fields,
        // which lost the code and the links this handler had added.
        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: ProblemCodes.ContentType, cancellationToken);

        return true;
    }

    private ProblemDetails FromDomainException(HttpContext httpContext, DomainException exception)
    {
        var problem = Create(StatusCodes.Status409Conflict, exception.Code, exception.Message);

        // The design asks this refusal to point to the existing employee, so a client can re-join them.
        if (exception is PersonalCodeAlreadyRegisteredException duplicate)
        {
            var href = linkGenerator.GetUriByName(httpContext, RouteNames.GetEmployee, new { employeeId = duplicate.ExistingEmployeeId });
            if (href is not null)
            {
                problem.Extensions["_links"] = new Dictionary<string, Link>
                {
                    ["existingEmployee"] = new Link(href, HttpMethods.Get)
                };
            }
        }

        return problem;
    }

    private static ProblemDetails Create(int status, string code, string detail)
    {
        var problem = new ProblemDetails
        {
            Status = status,
            Title = TitleFrom(code),
            Detail = detail
        };
        ProblemCodes.SetCode(problem, code);

        return problem;
    }

    /// <summary>Turns a code such as "time-entry-overlap" into the title "Time entry overlap".</summary>
    private static string TitleFrom(string code) =>
        char.ToUpperInvariant(code[0]) + code[1..].Replace('-', ' ');
}
