namespace EmployeeService.Api.Common;

/// <summary>
/// One entry of a resource's <c>_links</c>: where an operation is, and which HTTP method it takes.
/// </summary>
public sealed record Link(string Href, string Method);
