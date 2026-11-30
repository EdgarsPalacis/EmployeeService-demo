namespace EmployeeService.Api.Common;

/// <summary>
/// One page of a list. Its links lead to this page and, when they exist, to the next and the previous one.
/// </summary>
public sealed record PagedResource<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages) : Resource;
