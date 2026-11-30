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

        // Ids come from the domain. Without this, EF Core treats a new entity that has an id as an existing row.
        builder.HasKey(period => period.Id);
        builder.Property(period => period.Id).ValueGeneratedNever();

        builder.Property(period => period.StartDate).IsRequired();
        builder.Property(period => period.EndDate);

        builder.OwnsMany(period => period.HourlyRates, rates =>
        {
            rates.ToTable("EffectiveRates");
            rates.WithOwner().HasForeignKey(PeriodIdColumn);

            rates.Property(rate => rate.EffectiveFrom).IsRequired();
            rates.Property(rate => rate.Rate)
                .HasConversion(rate => rate.Value, value => new HourlyRate(value))
                .IsRequired();

            rates.HasKey(PeriodIdColumn, nameof(EffectiveRate.EffectiveFrom));
        });
        builder.Navigation(period => period.HourlyRates)
            .HasField("_rates")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
