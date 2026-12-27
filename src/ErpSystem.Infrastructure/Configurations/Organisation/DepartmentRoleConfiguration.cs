using ErpSystem.Domain.Models.Organisation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Organisation;

public class DepartmentRoleConfiguration : IEntityTypeConfiguration<DepartmentRole>
{
    public void Configure(EntityTypeBuilder<DepartmentRole> entity)
    {
        entity.ToTable("HR_DEPARTMENT_ROLE", table =>
        {
            // A row must say manager, supervisor, or both.
            table.HasCheckConstraint("CK_HR_DEPARTMENT_ROLE_HasRole", "[IsManager] = 1 OR [IsSupervisor] = 1");
        });
        entity.HasKey(e => e.DepartmentRoleId);

        // Many old managers, but one current manager per department.
        entity.HasIndex(e => e.DepartmentId, "UX_HR_DEPARTMENT_ROLE_OneManager")
            .IsUnique()
            .HasFilter("[IsManager] = 1 AND [ValidTo] IS NULL");

        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.Department).WithMany(p => p.DepartmentRoles)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_DEPARTMENT_ROLE_Department");

        entity.HasOne(e => e.Employee).WithMany(p => p.DepartmentRoles)
            .HasForeignKey(e => e.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_DEPARTMENT_ROLE_Employee");
    }
}
