using EmployeeService.Api.Common;

namespace EmployeeService.Api.Salary;

// What one employee would be paid for one month, as things stand now. Nothing is stored.
public sealed record SalaryPreviewResource(
    Guid EmployeeId,
    int Year,
    int Month,
    decimal Total,
    IReadOnlyList<SalaryCalculationLineResource> Lines) : Resource;
