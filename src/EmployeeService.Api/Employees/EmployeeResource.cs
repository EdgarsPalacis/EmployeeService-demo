using EmployeeService.Api.Common;

namespace EmployeeService.Api.Employees;

public sealed record EmployeeResource(
    Guid Id,
    string PersonalCode,
    string FirstName,
    string LastName,
    string Email,
    bool IsCurrentlyEmployed,
    CurrentEmploymentResource? CurrentEmployment) : Resource;
