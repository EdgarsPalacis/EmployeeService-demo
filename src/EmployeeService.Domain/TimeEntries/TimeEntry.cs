namespace EmployeeService.Domain.TimeEntries;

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

    public DateOnly WorkDate { get; private set; }

    public TimeRange TimeRange { get; private set; } = null!;

    public int Minutes => TimeRange.Minutes;

    internal void Update(DateOnly workDate, TimeRange range)
    {
        WorkDate = workDate;
        TimeRange = range;
    }
}
