namespace EmployeeService.Api.Salary;

// One employee's share of a monthly salary calculation: only that employee's lines and their sum.
public sealed record EmployeeSalaryCalculationResource(
    Guid SalaryCalculationId,
    int Year,
    int Month,
    string Status,
    DateTimeOffset FinalizedAt,
    DateTimeOffset? RevokedAt,
    decimal Total,
    IReadOnlyList<SalaryCalculationLineResource> Lines);
