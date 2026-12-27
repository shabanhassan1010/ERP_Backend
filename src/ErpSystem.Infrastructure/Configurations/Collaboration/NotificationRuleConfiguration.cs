using ErpSystem.Domain.Models.Collaboration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Collaboration;

public class NotificationRuleConfiguration : IEntityTypeConfiguration<NotificationRule>
{
    public void Configure(EntityTypeBuilder<NotificationRule> entity)
    {
        entity.ToTable("NOTIFICATION_RULE");
        entity.HasKey(e => e.NotificationRuleId);

        entity.Property(e => e.EventType).HasMaxLength(40).IsUnicode(false);
        entity.Property(e => e.RecipientRole).HasMaxLength(200).IsUnicode(false);
        entity.Property(e => e.IsEnabled).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkDomain).WithMany(p => p.NotificationRules)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_NOTIFICATION_RULE_WorkDomain");
    }
}
