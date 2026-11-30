using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeService.Api.ErrorHandling;

internal static class ProblemCodes
{
    public const string Validation = "validation";
    public const string NotFound = "not-found";
    public const string BadRequest = "bad-request";
    public const string UnexpectedError = "unexpected-error";

    public const string ContentType = "application/problem+json";

    private const string CodeKey = "code";
    private const string TraceIdKey = "traceId";
    private const string TypePrefix = "urn:employee-service:problem:";

    public static void SetCode(ProblemDetails problem, string code) => problem.Extensions[CodeKey] = code;

    public static void ApplyConventions(ProblemDetailsContext context) =>
        ApplyConventions(context.HttpContext, context.ProblemDetails);

    public static void ApplyConventions(HttpContext httpContext, ProblemDetails problem)
    {
        if (!problem.Extensions.TryGetValue(CodeKey, out var existing) || existing is not string code)
        {
            code = problem is HttpValidationProblemDetails
                ? Validation
                : problem.Status switch
                {
                    StatusCodes.Status400BadRequest => BadRequest,
                    StatusCodes.Status404NotFound => NotFound,
                    StatusCodes.Status500InternalServerError => UnexpectedError,
                    _ => "http-" + problem.Status
                };
            problem.Extensions[CodeKey] = code;
        }

        problem.Type = TypePrefix + code;
        problem.Instance ??= httpContext.Request.Path;

        // The framework adds the trace id only to the problems it builds itself.
        problem.Extensions.TryAdd(TraceIdKey, Activity.Current?.Id ?? httpContext.TraceIdentifier);
    }
}
