using EmployeeService.Api.Common;

namespace EmployeeService.Api.Salary;

public sealed record SalaryPreviewResource(
    Guid EmployeeId,
    int Year,
    int Month,
    decimal Total,
    IReadOnlyList<SalaryCalculationLineResource> Lines) : Resource;
