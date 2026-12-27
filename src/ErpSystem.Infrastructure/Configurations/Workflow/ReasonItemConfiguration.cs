using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class ReasonItemConfiguration : IEntityTypeConfiguration<ReasonItem>
{
    public void Configure(EntityTypeBuilder<ReasonItem> entity)
    {
        entity.ToTable("REASON_ITEM");
        entity.HasKey(e => e.ReasonItemId);

        entity.Property(e => e.NameEn).HasMaxLength(150);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.ReasonList).WithMany(p => p.Items)
            .HasForeignKey(e => e.ReasonListId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_REASON_ITEM_ReasonList");
    }
}
