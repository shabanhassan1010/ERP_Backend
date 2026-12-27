using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class WorkTaskConfiguration : IEntityTypeConfiguration<WorkTask>
{
    public void Configure(EntityTypeBuilder<WorkTask> entity)
    {
        #region Table and checks
        entity.ToTable("TASK", table =>
        {
            table.HasCheckConstraint("CK_TASK_ItemKind", "[ItemKind] = 2");
        });
        entity.HasKey(e => e.WorkItemId);
        #endregion

        #region Columns
        entity.Property(e => e.WorkItemId).ValueGeneratedNever();   // the id of its parent row
        entity.Property(e => e.EstimatedHours).HasPrecision(6, 2);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        // One to one with the header. ItemKind is part of the key, so a task can't sit on the header of a ticket.
        entity.HasOne(e => e.WorkItem).WithOne(p => p.Task)
            .HasForeignKey<WorkTask>(e => new { e.WorkItemId, e.ItemKind })
            .HasPrincipalKey<WorkItem>(p => new { p.WorkItemId, p.ItemKind })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TASK_WorkItem");

        entity.HasOne(e => e.Ticket).WithMany(p => p.Tasks)
            .HasForeignKey(e => e.TicketId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TASK_Ticket");

        entity.HasOne(e => e.Project).WithMany(p => p.Tasks)
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TASK_Project");

        entity.HasOne(e => e.Team).WithMany()
            .HasForeignKey(e => e.TeamId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TASK_Team");

        entity.HasOne(e => e.Assignee).WithMany()
            .HasForeignKey(e => e.AssigneeEmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TASK_Assignee");
        #endregion
    }
}
