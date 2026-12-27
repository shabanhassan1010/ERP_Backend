using ErpSystem.Domain.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Identity;

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> entity)
    {
        entity.ToTable("RefreshToken");
        entity.HasKey(e => e.Id);

        entity.HasIndex(e => e.TokenHash, "UQ_RefreshToken_TokenHash").IsUnique();

        entity.Property(e => e.TokenHash).HasMaxLength(128).IsUnicode(false);
        entity.Property(e => e.ReplacedByTokenHash).HasMaxLength(128).IsUnicode(false);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.User).WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_RefreshToken_User");
    }
}
