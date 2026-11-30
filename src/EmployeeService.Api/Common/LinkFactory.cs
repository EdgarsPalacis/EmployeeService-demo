namespace EmployeeService.Api.Common;

public sealed class LinkFactory(
    LinkGenerator linkGenerator,
    IHttpContextAccessor httpContextAccessor,
    EndpointDataSource endpointDataSource)
{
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

        return httpMethods[0];
    }
}
