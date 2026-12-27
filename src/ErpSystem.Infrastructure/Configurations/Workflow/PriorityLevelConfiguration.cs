using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class PriorityLevelConfiguration : IEntityTypeConfiguration<PriorityLevel>
{
    public void Configure(EntityTypeBuilder<PriorityLevel> entity)
    {
        entity.ToTable("LKP_PRIORITY_LEVEL");
        entity.HasKey(e => e.PriorityLevelId);

        entity.HasIndex(e => e.Code, "UQ_LKP_PRIORITY_LEVEL_Code").IsUnique();

        entity.Property(e => e.PriorityLevelId).ValueGeneratedNever();   // fixed numbers, not an identity
        entity.Property(e => e.Code).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        // Fixed rows. They go into the migration, so every database has them.
        entity.HasData(
            new PriorityLevel { PriorityLevelId = PriorityLevelCode.Critical, Code = "CRITICAL", Rank = 1 },
            new PriorityLevel { PriorityLevelId = PriorityLevelCode.High, Code = "HIGH", Rank = 2 },
            new PriorityLevel { PriorityLevelId = PriorityLevelCode.Normal, Code = "NORMAL", Rank = 3 },
            new PriorityLevel { PriorityLevelId = PriorityLevelCode.Low, Code = "LOW", Rank = 4 });
    }
}
