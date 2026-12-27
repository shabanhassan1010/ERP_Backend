using ErpSystem.Domain.Models.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkItems;

public class ProjectParticipantConfiguration : IEntityTypeConfiguration<ProjectParticipant>
{
    public void Configure(EntityTypeBuilder<ProjectParticipant> entity)
    {
        #region Table
        entity.ToTable("PROJECT_PARTICIPANT");
        entity.HasKey(e => e.ProjectParticipantId);
        #endregion

        #region Indexes
        entity.HasIndex(e => new { e.ProjectId, e.DepartmentId, e.TeamId }, "UX_PROJECT_PARTICIPANT_OneCurrentRow")
            .IsUnique()
            .HasFilter("[RemovedAt] IS NULL");

        // One owner (1) at a time.
        entity.HasIndex(e => e.ProjectId, "UX_PROJECT_PARTICIPANT_OneOwner")
            .IsUnique()
            .HasFilter("[RemovedAt] IS NULL AND [ParticipationRole] = 1");
        #endregion

        #region Columns
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        entity.HasOne(e => e.Project).WithMany(p => p.Participants)
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_PARTICIPANT_Project");

        entity.HasOne(e => e.Department).WithMany()
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_PARTICIPANT_Department");

        entity.HasOne(e => e.Team).WithMany()
            .HasForeignKey(e => e.TeamId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_PARTICIPANT_Team");

        entity.HasOne(e => e.AddedByEmployee).WithMany()
            .HasForeignKey(e => e.AddedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_PROJECT_PARTICIPANT_AddedByEmployee");
        #endregion
    }
}
