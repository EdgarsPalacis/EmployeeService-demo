using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeService.Api.ErrorHandling;

/// <summary>
/// The error codes the API itself produces, and the rules every Problem Details response follows.
/// Codes of business rule refusals come from the domain exceptions.
/// </summary>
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

    /// <summary>
    /// Runs for every Problem Details response, whoever created it: the exception handler,
    /// model validation, or the framework. It guarantees a code, a matching type and the request path.
    /// </summary>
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

        // The type is an identifier only. It does not resolve to a page.
        problem.Type = TypePrefix + code;
        problem.Instance ??= httpContext.Request.Path;

        // The id of this request, for finding it in logs and traces. The framework adds it to the problems
        // it builds itself; adding it here gives it to the ones built by the exception handler as well.
        problem.Extensions.TryAdd(TraceIdKey, Activity.Current?.Id ?? httpContext.TraceIdentifier);
    }
}
