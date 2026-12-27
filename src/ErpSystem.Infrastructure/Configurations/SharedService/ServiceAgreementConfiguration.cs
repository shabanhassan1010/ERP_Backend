using ErpSystem.Domain.Models.SharedService;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.SharedService;

public class ServiceAgreementConfiguration : IEntityTypeConfiguration<ServiceAgreement>
{
    public void Configure(EntityTypeBuilder<ServiceAgreement> entity)
    {
        #region Table and checks
        entity.ToTable("SERVICE_AGREEMENT", table =>
        {
            table.HasCheckConstraint("CK_SERVICE_AGREEMENT_Dates", "[ValidTo] IS NULL OR [ValidTo] >= [ValidFrom]");
        });
        entity.HasKey(e => e.AgreementId);

        // Other tables point at these columns together, not only at the id.
        entity.HasAlternateKey(e => new { e.AgreementId, e.WorkDomainId }).HasName("AK_SERVICE_AGREEMENT_Agreement_WorkDomain");
        #endregion

        #region Indexes
        // One open-ended agreement per department and company.
        entity.HasIndex(e => new { e.WorkDomainId, e.ServiceRecipientId }, "UX_SERVICE_AGREEMENT_OneOpenEnded")
            .IsUnique()
            .HasFilter("[ValidTo] IS NULL");
        #endregion

        #region Columns
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        entity.HasOne(e => e.WorkDomain).WithMany(p => p.Agreements)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_AGREEMENT_WorkDomain");

        entity.HasOne(e => e.ServiceRecipient).WithMany(p => p.Agreements)
            .HasForeignKey(e => e.ServiceRecipientId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_AGREEMENT_ServiceRecipient");

        // With the domain, so an agreement of IT can't use a policy of HR.
        entity.HasOne(e => e.SlaPolicy).WithMany()
            .HasForeignKey(e => new { e.SlaPolicyId, e.WorkDomainId })
            .HasPrincipalKey(p => new { p.SlaPolicyId, p.WorkDomainId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_AGREEMENT_SlaPolicy");

        entity.HasOne(e => e.Calendar).WithMany()
            .HasForeignKey(e => e.CalendarId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_AGREEMENT_Calendar");
        #endregion
    }
}
