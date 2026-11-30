namespace EmployeeService.Api.Common;

public sealed record CollectionResource<T>(IReadOnlyList<T> Items) : Resource;