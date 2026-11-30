using EmployeeService.Application.Common;
using EmployeeService.Application.Employees;
using EmployeeService.Application.Salary;
using EmployeeService.Application.TimeEntries;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.TimeEntries;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<RequestClock>();
        services.AddScoped<TimeReportService>();
        services.AddScoped<EmploymentService>();

        services.AddScoped<ListEmployeesHandler>();
        services.AddScoped<GetEmployeeHandler>();
        services.AddScoped<JoinEmployeeHandler>();
        services.AddScoped<UpdateEmployeeHandler>();
        services.AddScoped<LeaveEmployeeHandler>();
        services.AddScoped<UndoLeaveHandler>();
        services.AddScoped<RejoinEmployeeHandler>();
        services.AddScoped<ChangeRateHandler>();

        services.AddScoped<ListTimeEntriesHandler>();
        services.AddScoped<GetTimeEntryHandler>();
        services.AddScoped<ReportTimeHandler>();
        services.AddScoped<UpdateTimeEntryHandler>();
        services.AddScoped<DeleteTimeEntryHandler>();

        services.AddScoped<PreviewSalaryHandler>();
        services.AddScoped<ListSalaryCalculationsHandler>();
        services.AddScoped<ListEmployeeSalaryCalculationsHandler>();
        services.AddScoped<GetSalaryCalculationHandler>();
        services.AddScoped<CalculateSalaryHandler>();
        services.AddScoped<RevokeSalaryCalculationHandler>();

        return services;
    }
}