using ErpSystem.Domain.Models.Teams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Teams;

public class TeamConfiguration : IEntityTypeConfiguration<Team>
{
    public void Configure(EntityTypeBuilder<Team> entity)
    {
        entity.ToTable("TEAM");
        entity.HasKey(e => e.TeamId);

        // Two active teams of a department can't have the same name.
        entity.HasIndex(e => new { e.DepartmentId, e.NameEn }, "UX_TEAM_ActiveName")
            .IsUnique()
            .HasFilter("[IsActive] = 1");

        entity.Property(e => e.NameEn).HasMaxLength(100);
        entity.Property(e => e.NameAr).HasMaxLength(100);
        entity.Property(e => e.Description).HasMaxLength(500);
        entity.Property(e => e.DeactivationReason).HasMaxLength(500);
        entity.Property(e => e.RowVersion).IsRowVersion();
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.Department).WithMany()
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TEAM_Department");

        entity.HasOne(e => e.DeactivatedByEmployee).WithMany()
            .HasForeignKey(e => e.DeactivatedBy)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TEAM_DeactivatedByEmployee");
    }
}
