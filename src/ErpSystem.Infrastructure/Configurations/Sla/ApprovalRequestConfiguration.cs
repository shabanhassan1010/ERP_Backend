using ErpSystem.Domain.Models.Sla;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Sla;

public class ApprovalRequestConfiguration : IEntityTypeConfiguration<ApprovalRequest>
{
    public void Configure(EntityTypeBuilder<ApprovalRequest> entity)
    {
        entity.ToTable("APPROVAL_REQUEST");
        entity.HasKey(e => e.ApprovalRequestId);

        entity.Property(e => e.Comment).HasMaxLength(1000);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkItem).WithMany(p => p.ApprovalRequests)
            .HasForeignKey(e => e.WorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_APPROVAL_REQUEST_WorkItem");

        entity.HasOne(e => e.Transition).WithMany()
            .HasForeignKey(e => e.TransitionId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_APPROVAL_REQUEST_Transition");

        entity.HasOne(e => e.Approver).WithMany()
            .HasForeignKey(e => e.ApproverEmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_APPROVAL_REQUEST_Approver");
    }
}
