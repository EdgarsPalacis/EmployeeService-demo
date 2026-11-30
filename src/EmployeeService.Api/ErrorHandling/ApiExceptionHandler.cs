using EmployeeService.Api.Common;
using EmployeeService.Application.Common;
using EmployeeService.Domain.Common;
using EmployeeService.Domain.Employees.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeService.Api.ErrorHandling;

internal sealed class ApiExceptionHandler(LinkGenerator linkGenerator) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var problem = exception switch
        {
            DomainException domainException => FromDomainException(httpContext, domainException),
            EntityNotFoundException => Create(StatusCodes.Status404NotFound, ProblemCodes.NotFound, exception.Message),
            ArgumentException => Create(StatusCodes.Status400BadRequest, ProblemCodes.Validation, exception.Message),
            _ => null
        };

        if (problem is null) return false;

        ProblemCodes.ApplyConventions(httpContext, problem);

        // Written directly: IProblemDetailsService drops the code and links extensions.
        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        await httpContext.Response.WriteAsJsonAsync(problem, options: null, contentType: ProblemCodes.ContentType, cancellationToken);

        return true;
    }

    private ProblemDetails FromDomainException(HttpContext httpContext, DomainException exception)
    {
        var problem = Create(StatusCodes.Status409Conflict, exception.Code, exception.Message);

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

    private static string TitleFrom(string code) =>
        char.ToUpperInvariant(code[0]) + code[1..].Replace('-', ' ');
}
