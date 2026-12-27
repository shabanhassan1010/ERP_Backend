using ErpSystem.Domain.Models.Teams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Teams;

public class TeamEventConfiguration : IEntityTypeConfiguration<TeamEvent>
{
    public void Configure(EntityTypeBuilder<TeamEvent> entity)
    {
        entity.ToTable("TEAM_EVENT");
        entity.HasKey(e => e.TeamEventId);

        entity.Property(e => e.EventType).HasMaxLength(30).IsUnicode(false);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.Team).WithMany(p => p.Events)
            .HasForeignKey(e => e.TeamId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TEAM_EVENT_Team");

        entity.HasOne(e => e.ActorEmployee).WithMany()
            .HasForeignKey(e => e.ActorEmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_TEAM_EVENT_ActorEmployee");
    }
}
