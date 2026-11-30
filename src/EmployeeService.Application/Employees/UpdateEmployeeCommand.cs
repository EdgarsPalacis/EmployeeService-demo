namespace EmployeeService.Application.Employees;

public sealed record UpdateEmployeeCommand(
    string FirstName,
    string LastName,
    string Email);