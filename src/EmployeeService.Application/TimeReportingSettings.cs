namespace EmployeeService.Application;

public sealed class TimeReportingSettings
{
    public const string SectionName = "TimeReporting";

    public int MaxHoursPerDay { get; set; }

    public int MaxMinutesPerDay => MaxHoursPerDay * 60;
}