using EmployeeService.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeService.Infrastructure.Persistence.Configurations;

internal sealed class EmploymentPeriodConfiguration : IEntityTypeConfiguration<EmploymentPeriod>
{
    private const string PeriodIdColumn = "EmploymentPeriodId";

    public void Configure(EntityTypeBuilder<EmploymentPeriod> builder)
    {
        builder.ToTable("EmploymentPeriods");

        // Ids are created in the domain. Without ValueGeneratedNever, EF Core would take a new period
        // that already has an id for an existing row and try to update it instead of inserting it.
        builder.HasKey(period => period.Id);
        builder.Property(period => period.Id).ValueGeneratedNever();

        builder.Property(period => period.StartDate).IsRequired();
        builder.Property(period => period.EndDate);

        // The rate history is a value collection owned by the period: its own table,
        // one row per effective date, always loaded and saved with the period.
        builder.OwnsMany(period => period.EffectiveRates, rates =>
        {
            rates.ToTable("EffectiveRates");
            rates.WithOwner().HasForeignKey(PeriodIdColumn);

            rates.Property(rate => rate.EffectiveFrom).IsRequired();
            rates.Property(rate => rate.Rate)
                .HasConversion(rate => rate.Value, value => new HourlyRate(value))
                .IsRequired();

            // A period has at most one rate per date.
            rates.HasKey(PeriodIdColumn, nameof(EffectiveRate.EffectiveFrom));
        });
        builder.Navigation(period => period.EffectiveRates)
            .HasField("_rates")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
