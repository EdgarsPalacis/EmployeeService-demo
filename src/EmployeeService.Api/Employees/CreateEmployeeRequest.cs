using System.ComponentModel.DataAnnotations;

namespace EmployeeService.Api.Employees;

public sealed record CreateEmployeeRequest(
    string PersonalCode,
    [StringLength(100, MinimumLength = 1)] string FirstName,
    [StringLength(100, MinimumLength = 1)] string LastName,
    [StringLength(254)] string Email,
    DateOnly StartDate,
    [Range(0.01, 1_000_000)] decimal HourlyRate);