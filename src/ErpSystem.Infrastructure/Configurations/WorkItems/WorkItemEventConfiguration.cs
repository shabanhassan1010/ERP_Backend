using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class WorkItemEventConfiguration : IEntityTypeConfiguration<WorkItemEvent>
{
    public void Configure(EntityTypeBuilder<WorkItemEvent> entity)
    {
        entity.ToTable("WORK_ITEM_EVENT");
        entity.HasKey(e => e.EventId);

        entity.Property(e => e.EventType).HasMaxLength(40).IsUnicode(false);
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkItem).WithMany(p => p.Events)
            .HasForeignKey(e => e.WorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_EVENT_WorkItem");

        entity.HasOne(e => e.ActorUser).WithMany()
            .HasForeignKey(e => e.ActorUserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_EVENT_ActorUser");
    }
}
