using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class WorkflowStatusConfiguration : IEntityTypeConfiguration<WorkflowStatus>
{
    public void Configure(EntityTypeBuilder<WorkflowStatus> entity)
    {
        entity.ToTable("WORKFLOW_STATUS");
        entity.HasKey(e => e.StatusId);

        // Other tables point at these columns together, not only at the id.
        entity.HasAlternateKey(e => new { e.StatusId, e.StatusCategoryId, e.WorkDomainId, e.ItemKind }).HasName("AK_WORKFLOW_STATUS_Status_StatusCategory_WorkDomain_ItemKind");

        // One starting status per domain and kind.
        entity.HasIndex(e => new { e.WorkDomainId, e.ItemKind }, "UX_WORKFLOW_STATUS_OneInitial")
            .IsUnique()
            .HasFilter("[IsInitial] = 1");

        entity.Property(e => e.NameEn).HasMaxLength(100);
        entity.Property(e => e.NameAr).HasMaxLength(100);
        entity.Property(e => e.Color).HasMaxLength(7).IsUnicode(false);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkDomain).WithMany(p => p.Statuses)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORKFLOW_STATUS_WorkDomain");

        entity.HasOne(e => e.StatusCategory).WithMany()
            .HasForeignKey(e => e.StatusCategoryId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORKFLOW_STATUS_StatusCategory");
    }
}
