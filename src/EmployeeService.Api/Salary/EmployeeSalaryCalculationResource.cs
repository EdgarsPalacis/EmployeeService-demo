namespace EmployeeService.Api.Salary;

public sealed record EmployeeSalaryCalculationResource(
    Guid SalaryCalculationId,
    int Year,
    int Month,
    string Status,
    DateTimeOffset FinalizedAt,
    DateTimeOffset? RevokedAt,
    decimal Total,
    IReadOnlyList<SalaryCalculationLineResource> Lines);
