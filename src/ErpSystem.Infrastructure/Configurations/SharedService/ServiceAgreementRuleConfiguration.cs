using ErpSystem.Domain.Models.SharedService;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.SharedService;

public class ServiceAgreementRuleConfiguration : IEntityTypeConfiguration<ServiceAgreementRule>
{
    public void Configure(EntityTypeBuilder<ServiceAgreementRule> entity)
    {
        #region Table and checks
        entity.ToTable("SERVICE_AGREEMENT_RULE", table =>
        {
            // A rule changes the team, the policy, or both.
            table.HasCheckConstraint("CK_SERVICE_AGREEMENT_RULE_NotEmpty", "[DefaultTeamId] IS NOT NULL OR [SlaPolicyId] IS NOT NULL");
        });
        entity.HasKey(e => e.AgreementRuleId);
        #endregion

        #region Indexes
        entity.HasIndex(e => new { e.AgreementId, e.CategoryId }, "UQ_SERVICE_AGREEMENT_RULE_Agreement_Category").IsUnique();
        #endregion

        #region Columns
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");
        #endregion

        #region Relations
        // The next relations use the domain too: everything in a rule is of the domain of its agreement.
        entity.HasOne(e => e.Agreement).WithMany(p => p.Rules)
            .HasForeignKey(e => new { e.AgreementId, e.WorkDomainId })
            .HasPrincipalKey(p => new { p.AgreementId, p.WorkDomainId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_AGREEMENT_RULE_Agreement");

        entity.HasOne(e => e.WorkDomain).WithMany()
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_AGREEMENT_RULE_WorkDomain");

        entity.HasOne(e => e.Category).WithMany()
            .HasForeignKey(e => new { e.CategoryId, e.WorkDomainId })
            .HasPrincipalKey(p => new { p.CategoryId, p.WorkDomainId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_AGREEMENT_RULE_Category");

        entity.HasOne(e => e.DefaultTeam).WithMany()
            .HasForeignKey(e => e.DefaultTeamId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_AGREEMENT_RULE_DefaultTeam");

        entity.HasOne(e => e.SlaPolicy).WithMany()
            .HasForeignKey(e => new { e.SlaPolicyId, e.WorkDomainId })
            .HasPrincipalKey(p => new { p.SlaPolicyId, p.WorkDomainId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_SERVICE_AGREEMENT_RULE_SlaPolicy");
        #endregion
    }
}
