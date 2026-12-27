using ErpSystem.Domain.Models.Organisation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Organisation;

public class JobTitleConfiguration : IEntityTypeConfiguration<JobTitle>
{
    public void Configure(EntityTypeBuilder<JobTitle> entity)
    {
        entity.ToTable("HR_JOB_TITLE", table =>
            table.HasCheckConstraint("CK_HR_JOB_TITLE_PositionLevel", "[PositionLevel] BETWEEN 1 AND 4"));
        entity.HasKey(e => e.JobTitleId);

        // ReportingLineKeys points at this pair.
        entity.HasIndex(e => new { e.JobTitleId, e.PositionLevel }, "UQ_HR_JOB_TITLE_Id_PositionLevel").IsUnique();

        entity.Property(e => e.NameEn).HasMaxLength(100);
        entity.Property(e => e.NameAr).HasMaxLength(100);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
    }
}
