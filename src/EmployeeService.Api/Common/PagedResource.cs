namespace EmployeeService.Api.Common;

public sealed record PagedResource<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages) : Resource;
