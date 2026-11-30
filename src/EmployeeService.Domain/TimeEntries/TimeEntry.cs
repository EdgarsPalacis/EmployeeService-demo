namespace EmployeeService.Domain.TimeEntries;

/// <summary>
/// One stretch of work reported by an employee: the day worked and a time range within that day.
/// </summary>
/// <remarks>
/// An entry refers to its employee by id only. It cannot see the employee, the other entries
/// or the salary calculations, so it guards only its own shape, through <see cref="TimeEntries.TimeRange"/>.
/// The rules that need more (employment on the date, overlap, daily limit, month lock)
/// are checked by Employee.ReportTime and TimeReportingService before an entry is created or updated.
/// </remarks>
public sealed class TimeEntry
{
    private TimeEntry() {}

    internal TimeEntry(Guid employeeId, DateOnly workDate, TimeRange range)
    {
        Id = Guid.CreateVersion7();
        EmployeeId = employeeId;
        WorkDate = workDate;
        TimeRange = range;
    }

    public Guid Id { get; private set; }

    public Guid EmployeeId { get; private set; }

    /// <summary>The day the work was done.</summary>
    public DateOnly WorkDate { get; private set; }

    public TimeRange TimeRange { get; private set; } = null!;

    /// <summary>The length of the entry in whole minutes. Hours are never stored.</summary>
    public int Minutes => TimeRange.Minutes;

    /// <summary>
    /// Corrects the day and the times of the entry. The employee cannot be changed.
    /// </summary>
    internal void Update(DateOnly workDate, TimeRange range)
    {
        WorkDate = workDate;
        TimeRange = range;
    }
}
