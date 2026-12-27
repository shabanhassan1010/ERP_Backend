using ErpSystem.Domain.Models.SharedService;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.SharedService;

public class ServiceRecipientConfiguration : IEntityTypeConfiguration<ServiceRecipient>
{
    public void Configure(EntityTypeBuilder<ServiceRecipient> entity)
    {
        entity.ToTable("SERVICE_RECIPIENT");
        entity.HasKey(e => e.ServiceRecipientId);

        // A company of the group is a recipient once.
        entity.HasIndex(e => e.LinkedCompanyId, "UX_SERVICE_RECIPIENT_LinkedCompanyId")
            .IsUnique()
            .HasFilter("[LinkedCompanyId] IS NOT NULL");

        entity.Property(e => e.NameEn).HasMaxLength(150);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.LinkedCompany).WithMany()
            .HasForeignKey(e => e.LinkedCompanyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_RECIPIENT_LinkedCompany");
    }
}
