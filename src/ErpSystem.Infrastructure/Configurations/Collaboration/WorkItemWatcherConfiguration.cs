using ErpSystem.Domain.Models.Collaboration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Collaboration;

public class WorkItemWatcherConfiguration : IEntityTypeConfiguration<WorkItemWatcher>
{
    public void Configure(EntityTypeBuilder<WorkItemWatcher> entity)
    {
        entity.ToTable("WORK_ITEM_WATCHER");
        entity.HasKey(e => new { e.WorkItemId, e.UserId });

        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkItem).WithMany(p => p.Watchers)
            .HasForeignKey(e => e.WorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_WATCHER_WorkItem");

        entity.HasOne(e => e.User).WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_WATCHER_User");
    }
}
