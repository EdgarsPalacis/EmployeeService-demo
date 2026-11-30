using EmployeeService.Domain.Employees;
using EmployeeService.Domain.TimeEntries;
using Microsoft.EntityFrameworkCore;

namespace EmployeeService.Infrastructure.Persistence;

/// <summary>
/// The EF Core unit of work for the service. Entity mappings live in separate
/// IEntityTypeConfiguration classes in this assembly and are picked up automatically.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<TimeEntry> TimeEntries => Set<TimeEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
