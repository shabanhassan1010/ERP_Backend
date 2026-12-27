using ErpSystem.Domain.Models.Workflow;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Workflow;

public class WorkflowTransitionConfiguration : IEntityTypeConfiguration<WorkflowTransition>
{
    public void Configure(EntityTypeBuilder<WorkflowTransition> entity)
    {
        entity.ToTable("WORKFLOW_TRANSITION");
        entity.HasKey(e => e.TransitionId);

        entity.HasIndex(e => new { e.FromStatusId, e.ToStatusId, e.ActionCode }, "UQ_WORKFLOW_TRANSITION_From_To_Action").IsUnique();

        entity.Property(e => e.ActionCode).HasMaxLength(30).IsUnicode(false);
        entity.Property(e => e.NameEn).HasMaxLength(100);
        entity.Property(e => e.AllowedActors).HasMaxLength(200).IsUnicode(false);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.FromStatus).WithMany(p => p.Transitions)
            .HasForeignKey(e => e.FromStatusId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORKFLOW_TRANSITION_FromStatus");

        entity.HasOne(e => e.ToStatus).WithMany()
            .HasForeignKey(e => e.ToStatusId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORKFLOW_TRANSITION_ToStatus");

        entity.HasOne(e => e.ReasonList).WithMany()
            .HasForeignKey(e => e.ReasonListId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORKFLOW_TRANSITION_ReasonList");
    }
}
