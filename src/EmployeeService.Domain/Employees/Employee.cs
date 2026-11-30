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

    /// <summary>The period without an end date, if there is one. There is never more than one.</summary>
    private EmploymentPeriod? OpenPeriod => _employmentPeriods.SingleOrDefault(period => period.IsOpen);

    /// <summary>True while the employee has a period without an end date: the employee can leave or get a new rate, but not re-join.</summary>
    public bool HasOpenPeriod => OpenPeriod is not null;

    public bool IsEmployedOn(DateOnly workDate) => _employmentPeriods.Any(period => period.Covers(workDate));

    /// <summary>
    /// Creates a new employee together with the first employment period.
    /// The start date may be in the future.
    /// </summary>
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

    /// <summary>
    /// Ends the open employment period on the given date, the last day of employment.
    /// </summary>
    /// <remarks>
    /// The rule "the end date cannot be earlier than the employee's last reported time entry"
    /// is not checked here, because an employee cannot see its time entries.
    /// EmploymentService checks it before calling this method.
    /// </remarks>
    public void Leave(DateOnly endDate)
    {
        var period = OpenPeriod ?? throw EmployeeNotEmployedException.NoOpenPeriod();

        period.SetEndDate(endDate);
    }

    /// <summary>
    /// Clears the end date of the latest employment period, so the employee is employed again
    /// as if the leave had never been registered.
    /// </summary>
    public void UndoLeave()
    {
        if (OpenPeriod is not null) throw LeaveCannotBeUndoneException.NoLeaveRegistered();

        // An employee always has at least one period: Join creates the first.
        var latestPeriod = _employmentPeriods.MaxBy(period => period.StartDate)!;
        latestPeriod.Reopen();
    }

    /// <summary>
    /// Starts a new employment period for a returning employee. The start date may be in the future.
    /// </summary>
    public void Rejoin(DateOnly startDate, decimal hourlyRate)
    {
        if (OpenPeriod is not null) throw new EmployeeAlreadyEmployedException();

        // An employee always has at least one period, and with no open period the latest one has an end date.
        var latestPeriod = _employmentPeriods.MaxBy(period => period.StartDate)!;
        var previousEndDate = latestPeriod.EndDate!.Value;
        if (startDate <= previousEndDate) throw new EmploymentPeriodOverlapException(startDate, previousEndDate);

        _employmentPeriods.Add(new EmploymentPeriod(startDate, new HourlyRate(hourlyRate)));
    }

    /// <summary>
    /// Adds a rate to the open employment period, taking effect on the given date.
    /// </summary>
    /// <remarks>
    /// The rule "the effective date cannot be in a month with a finalised salary calculation"
    /// is not checked here, because an employee cannot see salary calculations.
    /// EmploymentService checks it before calling this method.
    /// </remarks>
    public void ChangeRate(DateOnly effectiveFrom, decimal hourlyRate)
    {
        var period = OpenPeriod ?? throw EmployeeNotEmployedException.NoOpenPeriod();

        period.ChangeRate(effectiveFrom, new HourlyRate(hourlyRate));
    }

    /// <summary>The rate in force on the given date, or null if the employee is not employed on it.</summary>
    public HourlyRate? RateOn(DateOnly date) => _employmentPeriods.SingleOrDefault(period => period.Covers(date))?.RateOn(date);

    /// <summary>
    /// Changes the names and the email. The personal code identifies the person and cannot be changed.
    /// </summary>
    /// <remarks>
    /// The rule "the email must be unique across employees" is not checked here,
    /// because an employee cannot see other employees. The use case checks it before calling this method.
    /// That check must ignore the employee being updated: a PUT sends the email on every update,
    /// so an unchanged email must not be reported as a duplicate of itself.
    /// </remarks>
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
