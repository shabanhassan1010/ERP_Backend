using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class WorkItemLinkConfiguration : IEntityTypeConfiguration<WorkItemLink>
{
    public void Configure(EntityTypeBuilder<WorkItemLink> entity)
    {
        entity.ToTable("WORK_ITEM_LINK");
        entity.HasKey(e => new { e.FromWorkItemId, e.ToWorkItemId, e.LinkType });

        entity.Property(e => e.CreatedBy).IsRequired();
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.FromWorkItem).WithMany(p => p.Links)
            .HasForeignKey(e => e.FromWorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_LINK_FromWorkItem");

        entity.HasOne(e => e.ToWorkItem).WithMany()
            .HasForeignKey(e => e.ToWorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_LINK_ToWorkItem");

        entity.HasOne(e => e.CreatedByEmployee).WithMany()
            .HasForeignKey(e => e.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_LINK_CreatedByEmployee");
    }
}
