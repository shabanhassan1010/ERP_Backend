using ErpSystem.Domain.Models.Sla;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Sla;

public class SlaPolicyConfiguration : IEntityTypeConfiguration<SlaPolicy>
{
    public void Configure(EntityTypeBuilder<SlaPolicy> entity)
    {
        entity.ToTable("SLA_POLICY");
        entity.HasKey(e => e.SlaPolicyId);

        // Other tables point at these columns together, not only at the id.
        entity.HasAlternateKey(e => new { e.SlaPolicyId, e.WorkDomainId }).HasName("AK_SLA_POLICY_SlaPolicy_WorkDomain");

        entity.Property(e => e.Name).HasMaxLength(100);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkDomain).WithMany(p => p.SlaPolicies)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SLA_POLICY_WorkDomain");
    }
}
