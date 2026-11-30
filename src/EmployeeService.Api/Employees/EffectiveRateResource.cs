namespace EmployeeService.Api.Employees;

public sealed record EffectiveRateResource(DateOnly EffectiveFrom, decimal HourlyRate);