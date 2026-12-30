using ErpSystem.Domain.Models.Organisation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Organisation;

public class EmployeeExitConfiguration : IEntityTypeConfiguration<EmployeeExit>
{
    public void Configure(EntityTypeBuilder<EmployeeExit> entity)
    {
        entity.ToTable("HR_EMPLOYEE_EXIT", table =>
            table.HasCheckConstraint("CK_HR_EMPLOYEE_EXIT_Dates", "[ReturnedOn] IS NULL OR [ReturnedOn] >= [LeftOn]"));
        entity.HasKey(e => e.EmployeeExitId);

        // Many old rows, but a person can't leave again before they come back.
        entity.HasIndex(e => e.EmployeeId, "UX_HR_EMPLOYEE_EXIT_OneOpen")
            .IsUnique()
            .HasFilter("[ReturnedOn] IS NULL");
        entity.HasIndex(e => e.EmployeeId, "IX_HR_EMPLOYEE_EXIT_EmployeeId");

        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.Employee).WithMany(p => p.Exits)
            .HasForeignKey(e => e.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_EMPLOYEE_EXIT_Employee");
    }
}
