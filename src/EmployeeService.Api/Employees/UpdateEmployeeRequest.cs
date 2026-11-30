using System.ComponentModel.DataAnnotations;

namespace EmployeeService.Api.Employees;

public sealed record UpdateEmployeeRequest(
    [StringLength(100, MinimumLength = 1)] string FirstName,
    [StringLength(100, MinimumLength = 1)] string LastName,
    [StringLength(254)] string Email);