using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Salary;
using EmployeeService.Domain.TimeEntries;
using EmployeeService.Infrastructure.Persistence;
using EmployeeService.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeService.Infrastructure;

/// <summary>
/// The single entry point through which the Api project wires up this layer.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<ITimeEntryRepository, TimeEntryRepository>();
        services.AddScoped<ISalaryCalculationRepository, SalaryCalculationRepository>();

        return services;
    }

    /// <summary>
    /// Creates the database if needed and applies pending migrations,
    /// so the solution runs without any manual database step.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync();
    }
}
