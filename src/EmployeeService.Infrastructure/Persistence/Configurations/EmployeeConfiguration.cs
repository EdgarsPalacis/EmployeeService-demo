using EmployeeService.Domain.Employees;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EmployeeService.Infrastructure.Persistence.Configurations;

internal sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    private const int NameMaxLength = 100;

    public void Configure(EntityTypeBuilder<Employee> builder)
    {
        builder.ToTable("Employees");

        // Ids are created in the domain, never by the database.
        builder.HasKey(employee => employee.Id);
        builder.Property(employee => employee.Id).ValueGeneratedNever();

        builder.Property(employee => employee.PersonalCode)
            .HasConversion(code => code.Value, value => new PersonalCode(value))
            .HasMaxLength(PersonalCode.MaxLength)
            .IsRequired();
        builder.HasIndex(employee => employee.PersonalCode).IsUnique();

        builder.Property(employee => employee.FirstName).HasMaxLength(NameMaxLength).IsRequired();
        builder.Property(employee => employee.LastName).HasMaxLength(NameMaxLength).IsRequired();

        // The email is stored in lower case by the value object, so a plain unique index
        // enforces uniqueness without regard to letter case.
        builder.Property(employee => employee.Email)
            .HasConversion(email => email.Value, value => new Email(value))
            .HasMaxLength(Email.MaxLength)
            .IsRequired();
        builder.HasIndex(employee => employee.Email).IsUnique();

        // The periods are part of the Employee aggregate: always loaded with it,
        // filled through the private field, and deleted with it.
        builder.HasMany(employee => employee.EmploymentPeriods)
            .WithOne()
            .HasForeignKey("EmployeeId")
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(employee => employee.EmploymentPeriods)
            .UsePropertyAccessMode(PropertyAccessMode.Field)
            .AutoInclude();
    }
}
