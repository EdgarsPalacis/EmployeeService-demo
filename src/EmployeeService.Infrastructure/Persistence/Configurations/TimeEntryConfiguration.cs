using EmployeeService.Domain.Employees;
using EmployeeService.Domain.TimeEntries;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeService.Infrastructure.Persistence.Configurations;

internal sealed class TimeEntryConfiguration : IEntityTypeConfiguration<TimeEntry>
{
    public void Configure(EntityTypeBuilder<TimeEntry> builder)
    {
        builder.ToTable("TimeEntries");

        // Ids are created in the domain, never by the database.
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();

        // A time entry is its own aggregate and knows its employee by id only, so there is no navigation.
        // The foreign key still guarantees the employee exists, and an employee with time entries cannot be deleted.
        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(entry => entry.EmployeeId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(entry => entry.WorkDate).IsRequired();

        // The time range is a value object stored in the entry's own row, as two columns.
        builder.ComplexProperty(entry => entry.TimeRange, range =>
        {
            range.Property(timeRange => timeRange.From).HasColumnName("FromTime").IsRequired();
            range.Property(timeRange => timeRange.To).HasColumnName("ToTime").IsRequired();
        });

        // Every rule and every list reads the entries of one employee, mostly for one day.
        builder.HasIndex(entry => new { entry.EmployeeId, entry.WorkDate });

        // The monthly salary calculation reads the entries of all employees for a date range.
        builder.HasIndex(entry => entry.WorkDate);
    }
}
