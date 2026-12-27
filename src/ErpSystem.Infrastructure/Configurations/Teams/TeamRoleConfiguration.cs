using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Teams;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Teams;

public class TeamRoleConfiguration : IEntityTypeConfiguration<TeamRole>
{
    public void Configure(EntityTypeBuilder<TeamRole> entity)
    {
        entity.ToTable("LKP_TEAM_ROLE");
        entity.HasKey(e => e.TeamRoleId);

        entity.HasIndex(e => e.Code, "UQ_LKP_TEAM_ROLE_Code").IsUnique();

        entity.Property(e => e.TeamRoleId).ValueGeneratedNever();   // fixed numbers, not an identity
        entity.Property(e => e.Code).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.NameEn).HasMaxLength(50);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        // Fixed rows. They go into the migration, so every database has them.
        entity.HasData(
            new TeamRole { TeamRoleId = TeamRoleCode.Member, Code = "MEMBER", NameEn = "Member" },
            new TeamRole { TeamRoleId = TeamRoleCode.KeyPerson, Code = "KEY_PERSON", NameEn = "Key Person" });
    }
}
