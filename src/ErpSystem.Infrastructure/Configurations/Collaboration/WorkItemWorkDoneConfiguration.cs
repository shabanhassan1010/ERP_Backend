using ErpSystem.Domain.Models.Collaboration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Collaboration;

public class WorkItemWorkDoneConfiguration : IEntityTypeConfiguration<WorkItemWorkDone>
{
    public void Configure(EntityTypeBuilder<WorkItemWorkDone> entity)
    {
        entity.ToTable("WORK_ITEM_WORK_DONE");
        entity.HasKey(e => e.WorkDoneId);

        entity.Property(e => e.Description).HasMaxLength(2000);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkItem).WithMany(p => p.WorkDone)
            .HasForeignKey(e => e.WorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_WORK_DONE_WorkItem");

        entity.HasOne(e => e.DoneByEmployee).WithMany()
            .HasForeignKey(e => e.DoneBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_WORK_DONE_DoneByEmployee");
    }
}
