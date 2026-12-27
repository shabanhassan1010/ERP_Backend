using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class StatusCategoryConfiguration : IEntityTypeConfiguration<StatusCategory>
{
    public void Configure(EntityTypeBuilder<StatusCategory> entity)
    {
        entity.ToTable("LKP_STATUS_CATEGORY");
        entity.HasKey(e => e.StatusCategoryId);

        entity.HasIndex(e => e.Code, "UQ_LKP_STATUS_CATEGORY_Code").IsUnique();

        entity.Property(e => e.StatusCategoryId).ValueGeneratedNever();   // fixed numbers, not an identity
        entity.Property(e => e.Code).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        // Fixed rows. They go into the migration, so every database has them.
        entity.HasData(
            new StatusCategory { StatusCategoryId = StatusCategoryCode.New, Code = "NEW", IsTerminal = false, CountsAsOpen = true },
            new StatusCategory { StatusCategoryId = StatusCategoryCode.Open, Code = "OPEN", IsTerminal = false, CountsAsOpen = true },
            new StatusCategory { StatusCategoryId = StatusCategoryCode.InProgress, Code = "IN_PROGRESS", IsTerminal = false, CountsAsOpen = true },
            new StatusCategory { StatusCategoryId = StatusCategoryCode.OnHold, Code = "ON_HOLD", IsTerminal = false, CountsAsOpen = true },
            new StatusCategory { StatusCategoryId = StatusCategoryCode.Resolved, Code = "RESOLVED", IsTerminal = false, CountsAsOpen = true },
            new StatusCategory { StatusCategoryId = StatusCategoryCode.Closed, Code = "CLOSED", IsTerminal = true, CountsAsOpen = false },
            new StatusCategory { StatusCategoryId = StatusCategoryCode.Cancelled, Code = "CANCELLED", IsTerminal = true, CountsAsOpen = false });
    }
}
