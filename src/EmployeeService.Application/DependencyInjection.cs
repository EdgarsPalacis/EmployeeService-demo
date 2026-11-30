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

        services.AddScoped<EmployeeAppService>();
        services.AddScoped<TimeEntryAppService>();
        services.AddScoped<SalaryAppService>();

        return services;
    }
}