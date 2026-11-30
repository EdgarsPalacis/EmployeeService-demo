using System.ComponentModel.DataAnnotations;

namespace EmployeeService.Api.Employees;

public sealed record ChangeRateRequest(
    DateOnly EffectiveFrom,
    [Range(0.01, 1_000_000)] decimal HourlyRate);
