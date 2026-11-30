using EmployeeService.Application.Employees;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<EmployeeAppService>();

        return services;
    }
}