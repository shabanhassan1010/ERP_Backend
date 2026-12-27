using ErpSystem.Domain.Models.Collaboration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Collaboration;

public class UserNotificationConfiguration : IEntityTypeConfiguration<UserNotification>
{
    public void Configure(EntityTypeBuilder<UserNotification> entity)
    {
        entity.ToTable("USER_NOTIFICATION");
        entity.HasKey(e => e.UserNotificationId);

        // A person gets the same message once.
        entity.HasIndex(e => new { e.OutboxId, e.UserId }, "UQ_USER_NOTIFICATION_Outbox_User").IsUnique();

        // For the bell: the unread ones of a person.
        entity.HasIndex(e => new { e.UserId, e.ReadAt }, "IX_USER_NOTIFICATION_User_Read");

        entity.Property(e => e.PageKey).HasMaxLength(50).IsUnicode(false);
        entity.Property(e => e.Title).HasMaxLength(200);
        entity.Property(e => e.Body).HasMaxLength(500);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.User).WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_USER_NOTIFICATION_User");

        entity.HasOne(e => e.OutboxMessage).WithMany(p => p.Notifications)
            .HasForeignKey(e => e.OutboxId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_USER_NOTIFICATION_OutboxMessage");

        entity.HasOne(e => e.WorkItem).WithMany()
            .HasForeignKey(e => e.WorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_USER_NOTIFICATION_WorkItem");
    }
}
