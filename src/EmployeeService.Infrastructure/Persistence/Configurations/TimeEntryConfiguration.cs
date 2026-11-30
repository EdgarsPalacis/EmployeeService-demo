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

        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();

        builder.HasOne<Employee>()
            .WithMany()
            .HasForeignKey(entry => entry.EmployeeId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(entry => entry.WorkDate).IsRequired();

        builder.ComplexProperty(entry => entry.TimeRange, range =>
        {
            range.Property(timeRange => timeRange.From).HasColumnName("FromTime").IsRequired();
            range.Property(timeRange => timeRange.To).HasColumnName("ToTime").IsRequired();
        });

        builder.HasIndex(entry => new { entry.EmployeeId, entry.WorkDate });

        builder.HasIndex(entry => entry.WorkDate);
    }
}
