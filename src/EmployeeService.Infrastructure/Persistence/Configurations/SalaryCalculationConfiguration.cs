using System.Globalization;
using EmployeeService.Domain.Employees;
using EmployeeService.Domain.SalaryCalculations;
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

        builder.HasKey(calculation => calculation.Id);
        builder.Property(calculation => calculation.Id).ValueGeneratedNever();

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

        builder.Ignore(calculation => calculation.Total);

        // One finalized calculation per month; revoked ones do not count.
        builder.HasIndex(calculation => calculation.YearMonth)
            .IsUnique()
            .HasFilter("\"Status\" = 'Finalized'");

        builder.OwnsMany(calculation => calculation.Lines, lines =>
        {
            lines.ToTable("SalaryCalculationLines");
            lines.WithOwner().HasForeignKey(CalculationIdColumn);

            lines.Property<int>(LineIdColumn).ValueGeneratedOnAdd();
            lines.HasKey(LineIdColumn);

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
