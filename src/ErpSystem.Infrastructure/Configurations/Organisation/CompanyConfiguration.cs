using ErpSystem.Domain.Models.Organisation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Organisation;

public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> entity)
    {
        entity.ToTable("HR_COMPANY");
        entity.HasKey(e => e.CompanyId);

        entity.HasIndex(e => e.Code, "UQ_HR_COMPANY_Code").IsUnique();

        entity.Property(e => e.Code).HasMaxLength(20).IsUnicode(false);   // varchar: a code has no Arabic letters
        entity.Property(e => e.NameEn).HasMaxLength(150);
        entity.Property(e => e.NameAr).HasMaxLength(150);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        // Restrict everywhere: a row that others point at can't be deleted.
        entity.HasOne(e => e.ParentCompany).WithMany(p => p.SubCompanies)
            .HasForeignKey(e => e.ParentCompanyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_COMPANY_ParentCompany");
    }
}
