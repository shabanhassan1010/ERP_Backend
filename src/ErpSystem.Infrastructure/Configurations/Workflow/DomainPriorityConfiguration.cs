using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class DomainPriorityConfiguration : IEntityTypeConfiguration<DomainPriority>
{
    public void Configure(EntityTypeBuilder<DomainPriority> entity)
    {
        entity.ToTable("DOMAIN_PRIORITY");
        entity.HasKey(e => e.PriorityId);

        // Other tables point at these columns together, not only at the id.
        entity.HasAlternateKey(e => new { e.PriorityId, e.WorkDomainId }).HasName("AK_DOMAIN_PRIORITY_Priority_WorkDomain");

        entity.HasIndex(e => new { e.WorkDomainId, e.PriorityLevelId }, "UQ_DOMAIN_PRIORITY_Domain_Level").IsUnique();

        // One default priority per domain.
        entity.HasIndex(e => e.WorkDomainId, "UX_DOMAIN_PRIORITY_OneDefault")
            .IsUnique()
            .HasFilter("[IsDefault] = 1");

        entity.Property(e => e.NameEn).HasMaxLength(50);
        entity.Property(e => e.NameAr).HasMaxLength(50);
        entity.Property(e => e.Color).HasMaxLength(7).IsUnicode(false);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkDomain).WithMany(p => p.Priorities)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_DOMAIN_PRIORITY_WorkDomain");

        entity.HasOne(e => e.PriorityLevel).WithMany()
            .HasForeignKey(e => e.PriorityLevelId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_DOMAIN_PRIORITY_PriorityLevel");
    }
}
