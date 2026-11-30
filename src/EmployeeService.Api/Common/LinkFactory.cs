namespace EmployeeService.Api.Common;

/// <summary>
/// Builds the links of a resource from the routes of the application.
/// A link is asked for by operation name, which is also the route name: the address comes from
/// the route's template and the HTTP method from the action's attribute, so neither is written twice.
/// </summary>
public sealed class LinkFactory(
    LinkGenerator linkGenerator,
    IHttpContextAccessor httpContextAccessor,
    EndpointDataSource endpointDataSource)
{
    /// <summary>
    /// The link to an operation, for example <c>To(RouteNames.LeaveEmployee, new { employeeId })</c>.
    /// Route values that are not part of the path become query parameters.
    /// </summary>
    public Link To(string operation, object? routeValues = null)
    {
        var httpContext = httpContextAccessor.HttpContext
            ?? throw new InvalidOperationException("Links can only be built while a request is being handled.");

        var href = linkGenerator.GetUriByName(httpContext, operation, routeValues)
            ?? throw new InvalidOperationException($"No route is named '{operation}', or its route values are incomplete.");

        return new Link(href, HttpMethodOf(operation));
    }

    private string HttpMethodOf(string operation)
    {
        var endpoint = endpointDataSource.Endpoints.FirstOrDefault(candidate =>
            candidate.Metadata.GetMetadata<IRouteNameMetadata>()?.RouteName == operation);

        var httpMethods = endpoint?.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods;
        if (httpMethods is null || httpMethods.Count == 0)
        {
            throw new InvalidOperationException($"The route named '{operation}' declares no HTTP method.");
        }

        // Every action in this API answers exactly one HTTP method.
        return httpMethods[0];
    }
}
