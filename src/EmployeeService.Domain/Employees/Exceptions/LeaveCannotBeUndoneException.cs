using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class LeaveCannotBeUndoneException : DomainException
{
    private LeaveCannotBeUndoneException(string message) : base("leave-cannot-be-undone", message) {}

    public static LeaveCannotBeUndoneException NoLeaveRegistered() =>
        new("The employee's latest employment period has no end date, so there is no leave to undo.");
}
