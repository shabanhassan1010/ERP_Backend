using ErpSystem.Domain.Models.Teams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Teams;

public class TeamMemberConfiguration : IEntityTypeConfiguration<TeamMember>
{
    public void Configure(EntityTypeBuilder<TeamMember> entity)
    {
        #region Table and checks
        entity.ToTable("TEAM_MEMBER", table =>
        {
            table.HasCheckConstraint("CK_TEAM_MEMBER_Dates", "[ValidTo] > [ValidFrom]");
        });
        entity.HasKey(e => e.TeamMemberId);
        #endregion

        #region Indexes
        // A person is in a team once at a time.
        entity.HasIndex(e => new { e.TeamId, e.EmployeeId }, "UX_TEAM_MEMBER_OneCurrentRow")
            .IsUnique()
            .HasFilter("[ValidTo] IS NULL");

        // One Key Person (2) at a time.
        entity.HasIndex(e => e.TeamId, "UX_TEAM_MEMBER_OneKeyPerson")
            .IsUnique()
            .HasFilter("[ValidTo] IS NULL AND [Role] = 2");
        #endregion

        #region Columns
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        entity.HasOne(e => e.Team).WithMany(p => p.Members)
            .HasForeignKey(e => e.TeamId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TEAM_MEMBER_Team");

        entity.HasOne(e => e.Employee).WithMany()
            .HasForeignKey(e => e.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TEAM_MEMBER_Employee");

        entity.HasOne(e => e.TeamRole).WithMany()
            .HasForeignKey(e => e.Role)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TEAM_MEMBER_TeamRole");

        entity.HasOne(e => e.AddedByEmployee).WithMany()
            .HasForeignKey(e => e.AddedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TEAM_MEMBER_AddedByEmployee");

        entity.HasOne(e => e.EndedByEmployee).WithMany()
            .HasForeignKey(e => e.EndedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TEAM_MEMBER_EndedByEmployee");
        #endregion
    }
}
