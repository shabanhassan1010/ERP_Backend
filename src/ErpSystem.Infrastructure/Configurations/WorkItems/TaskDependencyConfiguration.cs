using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class TaskDependencyConfiguration : IEntityTypeConfiguration<TaskDependency>
{
    public void Configure(EntityTypeBuilder<TaskDependency> entity)
    {
        entity.ToTable("TASK_DEPENDENCY", table =>
        {
            table.HasCheckConstraint("CK_TASK_DEPENDENCY_NotItself", "[PredecessorTaskId] <> [SuccessorTaskId]");
        });
        entity.HasKey(e => new { e.PredecessorTaskId, e.SuccessorTaskId });

        entity.Property(e => e.CreatedBy).IsRequired();
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.PredecessorTask).WithMany(p => p.Successors)
            .HasForeignKey(e => e.PredecessorTaskId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TASK_DEPENDENCY_PredecessorTask");

        entity.HasOne(e => e.SuccessorTask).WithMany(p => p.Predecessors)
            .HasForeignKey(e => e.SuccessorTaskId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TASK_DEPENDENCY_SuccessorTask");

        entity.HasOne(e => e.CreatedByEmployee).WithMany()
            .HasForeignKey(e => e.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TASK_DEPENDENCY_CreatedByEmployee");
    }
}
