namespace EmployeeService.Application.Employees;

public sealed record JoinEmployeeCommand(
    string PersonalCode,
    string FirstName,
    string LastName,
    string Email,
    DateOnly StartDate,
    decimal HourlyRate);
