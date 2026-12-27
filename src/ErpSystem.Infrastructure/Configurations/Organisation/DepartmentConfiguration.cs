using ErpSystem.Domain.Models.Organisation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Organisation;

public class DepartmentConfiguration : IEntityTypeConfiguration<Department>
{
    public void Configure(EntityTypeBuilder<Department> entity)
    {
        entity.ToTable("HR_DEPARTMENT");
        entity.HasKey(e => e.DepartmentId);

        // A code is used once inside a company. Another company may use the same code.
        entity.HasIndex(e => new { e.CompanyId, e.Code }, "UQ_HR_DEPARTMENT_Company_Code").IsUnique();

        entity.Property(e => e.Code).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.NameEn).HasMaxLength(150);
        entity.Property(e => e.NameAr).HasMaxLength(150);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.Company).WithMany(p => p.Departments)
            .HasForeignKey(e => e.CompanyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_DEPARTMENT_Company");

        entity.HasOne(e => e.Branch).WithMany(p => p.Departments)
            .HasForeignKey(e => e.BranchId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_DEPARTMENT_Branch");

        entity.HasOne(e => e.DepartmentType).WithMany(p => p.Departments)
            .HasForeignKey(e => e.DepartmentTypeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_DEPARTMENT_DepartmentType");
    }
}
