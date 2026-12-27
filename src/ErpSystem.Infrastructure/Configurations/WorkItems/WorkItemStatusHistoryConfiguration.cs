using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class WorkItemStatusHistoryConfiguration : IEntityTypeConfiguration<WorkItemStatusHistory>
{
    public void Configure(EntityTypeBuilder<WorkItemStatusHistory> entity)
    {
        #region Table
        entity.ToTable("WORK_ITEM_STATUS_HISTORY");
        entity.HasKey(e => e.StatusHistoryId);
        #endregion

        #region Indexes
        // Many old rows, but one current status.
        entity.HasIndex(e => e.WorkItemId, "UX_WORK_ITEM_STATUS_HISTORY_OneCurrentStatus")
            .IsUnique()
            .HasFilter("[ExitedAt] IS NULL");
        #endregion

        #region Columns
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        entity.HasOne(e => e.WorkItem).WithMany(p => p.StatusHistory)
            .HasForeignKey(e => e.WorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_STATUS_HISTORY_WorkItem");

        entity.HasOne(e => e.Status).WithMany()
            .HasForeignKey(e => e.StatusId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_STATUS_HISTORY_Status");

        entity.HasOne(e => e.StatusCategory).WithMany()
            .HasForeignKey(e => e.StatusCategoryId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_STATUS_HISTORY_StatusCategory");

        entity.HasOne(e => e.EnteredByEmployee).WithMany()
            .HasForeignKey(e => e.EnteredBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_STATUS_HISTORY_EnteredByEmployee");

        entity.HasOne(e => e.ReasonItem).WithMany()
            .HasForeignKey(e => e.ReasonItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_STATUS_HISTORY_ReasonItem");
        #endregion
    }
}
