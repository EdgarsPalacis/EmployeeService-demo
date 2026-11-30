using System.Globalization;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.Salary;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeService.Infrastructure.Persistence.Configurations;

internal sealed class SalaryCalculationConfiguration : IEntityTypeConfiguration<SalaryCalculation>
{
    private const string CalculationIdColumn = "SalaryCalculationId";
    private const string LineIdColumn = "Id";

    public void Configure(EntityTypeBuilder<SalaryCalculation> builder)
    {
        builder.ToTable("SalaryCalculations");

        // Ids are created in the domain, never by the database.
        builder.HasKey(calculation => calculation.Id);
        builder.Property(calculation => calculation.Id).ValueGeneratedNever();

        // The month is stored as text in the form 2026-05, which sorts in calendar order.
        builder.Property(calculation => calculation.YearMonth)
            .HasConversion(yearMonth => yearMonth.ToString(), value => ParseYearMonth(value))
            .HasColumnName("Month")
            .HasMaxLength(7)
            .IsRequired();

        builder.Property(calculation => calculation.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(calculation => calculation.FinalizedAt).IsRequired();
        builder.Property(calculation => calculation.RevokedAt);

        // The total is derived from the lines, never stored.
        builder.Ignore(calculation => calculation.Total);

        // A month can have many revoked calculations but only one finalized one.
        // The application checks this first; the index holds when two requests arrive together.
        builder.HasIndex(calculation => calculation.YearMonth)
            .IsUnique()
            .HasFilter("\"Status\" = 'Finalized'");

        // The lines are values owned by the calculation: their own table,
        // always loaded and saved with it, and never changed after it is created.
        builder.OwnsMany(calculation => calculation.Lines, lines =>
        {
            lines.ToTable("SalaryCalculationLines");
            lines.WithOwner().HasForeignKey(CalculationIdColumn);

            // A line has no identity in the domain; the table needs a key, so the database numbers the rows.
            lines.Property<int>(LineIdColumn).ValueGeneratedOnAdd();
            lines.HasKey(LineIdColumn);

            // A line always belongs to a real employee, and an employee who has been paid cannot be deleted.
            // There is no navigation: the calculation knows the employee by id only.
            lines.Property(line => line.EmployeeId).IsRequired();
            lines.HasOne<Employee>()
                .WithMany()
                .HasForeignKey(line => line.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            lines.Property(line => line.EmploymentPeriodId).IsRequired();

            lines.Property(line => line.Rate)
                .HasConversion(rate => rate.Value, value => new HourlyRate(value))
                .IsRequired();
            lines.Property(line => line.FirstWorkDate).IsRequired();
            lines.Property(line => line.LastWorkDate).IsRequired();
            lines.Property(line => line.Minutes).IsRequired();
            lines.Property(line => line.Amount)
                .HasConversion(amount => amount.Amount, value => new Money(value))
                .IsRequired();
        });
        builder.Navigation(calculation => calculation.Lines)
            .HasField("_lines")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }

    private static YearMonth ParseYearMonth(string value) =>
        new(int.Parse(value.AsSpan(0, 4), CultureInfo.InvariantCulture), int.Parse(value.AsSpan(5, 2), CultureInfo.InvariantCulture));
}
