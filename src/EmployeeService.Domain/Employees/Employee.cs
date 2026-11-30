using EmployeeService.Domain.Employees.Exceptions;
using EmployeeService.Domain.TimeEntries;

namespace EmployeeService.Domain.Employees;

public sealed class Employee
{
    private readonly List<EmploymentPeriod> _employmentPeriods = [];

    private Employee() {}

    public Guid Id { get; private set; }

    public PersonalCode PersonalCode { get; private set; } = null!;

    public string FirstName { get; private set; } = null!;

    public string LastName { get; private set; } = null!;

    public Email Email { get; private set; } = null!;

    public IReadOnlyCollection<EmploymentPeriod> EmploymentPeriods => _employmentPeriods;

    private EmploymentPeriod? OpenPeriod => _employmentPeriods.SingleOrDefault(period => period.IsOpen);

    public bool HasOpenPeriod => OpenPeriod is not null;

    public bool IsEmployedOn(DateOnly workDate) => _employmentPeriods.Any(period => period.Covers(workDate));

    public static Employee Join(string personalCode, string firstName, string lastName, string email, DateOnly startDate, decimal hourlyRate)
    {
        var employee = new Employee
        {
            Id = Guid.CreateVersion7(),
            PersonalCode = new PersonalCode(personalCode),
            FirstName = RequireName(firstName, nameof(firstName)),
            LastName = RequireName(lastName, nameof(lastName)),
            Email = new Email(email)
        };
        employee._employmentPeriods.Add(new EmploymentPeriod(startDate, new HourlyRate(hourlyRate)));
        return employee;
    }

    public void Leave(DateOnly endDate)
    {
        var period = OpenPeriod ?? throw EmployeeNotEmployedException.NoOpenPeriod();

        period.SetEndDate(endDate);
    }

    public void UndoLeave()
    {
        if (OpenPeriod is not null) throw LeaveCannotBeUndoneException.NoLeaveRegistered();

        var latestPeriod = _employmentPeriods.MaxBy(period => period.StartDate)!;
        latestPeriod.Reopen();
    }

    public void Rejoin(DateOnly startDate, decimal hourlyRate)
    {
        if (OpenPeriod is not null) throw new EmployeeAlreadyEmployedException();

        var latestPeriod = _employmentPeriods.MaxBy(period => period.StartDate)!;
        var previousEndDate = latestPeriod.EndDate!.Value;
        if (startDate <= previousEndDate) throw new EmploymentPeriodOverlapException(startDate, previousEndDate);

        _employmentPeriods.Add(new EmploymentPeriod(startDate, new HourlyRate(hourlyRate)));
    }

    public void ChangeRate(DateOnly effectiveFrom, decimal hourlyRate)
    {
        var period = OpenPeriod ?? throw EmployeeNotEmployedException.NoOpenPeriod();

        period.ChangeRate(effectiveFrom, new HourlyRate(hourlyRate));
    }

    public HourlyRate? RateOn(DateOnly date) => _employmentPeriods.SingleOrDefault(period => period.Covers(date))?.RateOn(date);

    public void UpdateDetails(string firstName, string lastName, string email)
    {
        // Validate everything first, so a rejected update leaves the employee unchanged.
        var newFirstName = RequireName(firstName, nameof(firstName));
        var newLastName = RequireName(lastName, nameof(lastName));
        var newEmail = new Email(email);

        FirstName = newFirstName;
        LastName = newLastName;
        Email = newEmail;
    }
    
    public TimeEntry ReportTime(DateOnly workDate, TimeOnly fromTime, TimeOnly toTime)
    {
        if (!IsEmployedOn(workDate)) throw EmployeeNotEmployedException.OnDate(workDate);

        return new TimeEntry(Id, workDate, new TimeRange(fromTime, toTime));
    }

    private static string RequireName(string value, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(value, parameterName);

        var trimmed = value.Trim();
        if (trimmed.Length == 0) throw new ArgumentException("A name cannot be empty.", parameterName);

        return trimmed;
    }
}
