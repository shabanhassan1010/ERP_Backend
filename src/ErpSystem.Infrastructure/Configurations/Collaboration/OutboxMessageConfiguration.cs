using ErpSystem.Domain.Models.Collaboration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Collaboration;

public class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> entity)
    {
        entity.ToTable("OUTBOX_MESSAGE");
        entity.HasKey(e => e.OutboxId);

        // The worker reads only what is not sent yet.
        entity.HasIndex(e => e.ProcessedAt, "IX_OUTBOX_MESSAGE_NotSent").HasFilter("[ProcessedAt] IS NULL");

        entity.Property(e => e.MessageType).HasMaxLength(50).IsUnicode(false);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkItem).WithMany()
            .HasForeignKey(e => e.WorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_OUTBOX_MESSAGE_WorkItem");
    }
}
