using ErpSystem.Domain.Models.Sla;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Sla;

public class SlaTargetConfiguration : IEntityTypeConfiguration<SlaTarget>
{
    public void Configure(EntityTypeBuilder<SlaTarget> entity)
    {
        entity.ToTable("SLA_TARGET");
        entity.HasKey(e => e.SlaTargetId);

        entity.HasIndex(e => new { e.SlaPolicyId, e.PriorityLevelId, e.Metric }, "UQ_SLA_TARGET_Policy_Level_Metric").IsUnique();

        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.SlaPolicy).WithMany(p => p.Targets)
            .HasForeignKey(e => e.SlaPolicyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SLA_TARGET_SlaPolicy");

        entity.HasOne(e => e.PriorityLevel).WithMany()
            .HasForeignKey(e => e.PriorityLevelId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SLA_TARGET_PriorityLevel");
    }
}
