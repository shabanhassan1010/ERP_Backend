using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class WorkItemAssignmentConfiguration : IEntityTypeConfiguration<WorkItemAssignment>
{
    public void Configure(EntityTypeBuilder<WorkItemAssignment> entity)
    {
        #region Table
        entity.ToTable("WORK_ITEM_ASSIGNMENT");
        entity.HasKey(e => e.WorkItemAssignmentId);
        #endregion

        #region Indexes
        // Many old rows, but one current holder.
        entity.HasIndex(e => e.WorkItemId, "UX_WORK_ITEM_ASSIGNMENT_OneCurrentHolder")
            .IsUnique()
            .HasFilter("[EndedAt] IS NULL");
        #endregion

        #region Columns
        entity.Property(e => e.Reason).HasMaxLength(500);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        entity.HasOne(e => e.WorkItem).WithMany(p => p.Assignments)
            .HasForeignKey(e => e.WorkItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_ASSIGNMENT_WorkItem");

        entity.HasOne(e => e.Team).WithMany()
            .HasForeignKey(e => e.TeamId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_ASSIGNMENT_Team");

        entity.HasOne(e => e.Employee).WithMany()
            .HasForeignKey(e => e.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_ASSIGNMENT_Employee");

        entity.HasOne(e => e.AssignedByEmployee).WithMany()
            .HasForeignKey(e => e.AssignedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_ASSIGNMENT_AssignedByEmployee");

        entity.HasOne(e => e.ReasonItem).WithMany()
            .HasForeignKey(e => e.ReasonItemId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_ITEM_ASSIGNMENT_ReasonItem");
        #endregion
    }
}
