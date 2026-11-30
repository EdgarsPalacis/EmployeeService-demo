using System.ComponentModel.DataAnnotations;

namespace EmployeeService.Api.Salary;

public sealed record CalculateSalaryRequest(
    [Range(1, 9999)] int Year,
    [Range(1, 12)] int Month);
