using EmployeeService.Domain.Common;

namespace EmployeeService.Domain.Employees.Exceptions;

public sealed class LeaveCannotBeUndone : DomainException
{
    private LeaveCannotBeUndone(string message) : base("leave-cannot-be-undone", message) {}

    public static LeaveCannotBeUndone NoLeaveRegistered() =>
        new("The employee's latest employment period has no end date, so there is no leave to undo.");
}
