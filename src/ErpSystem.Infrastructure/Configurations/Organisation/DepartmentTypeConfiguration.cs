using ErpSystem.Domain.Models.Organisation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Organisation;

public class DepartmentTypeConfiguration : IEntityTypeConfiguration<DepartmentType>
{
    public void Configure(EntityTypeBuilder<DepartmentType> entity)
    {
        entity.ToTable("HR_DEPARTMENT_TYPE");
        entity.HasKey(e => e.DepartmentTypeId);

        entity.Property(e => e.NameEn).HasMaxLength(100);
        entity.Property(e => e.NameAr).HasMaxLength(100);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
    }
}
