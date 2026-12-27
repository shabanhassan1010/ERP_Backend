using ErpSystem.Domain.Models.WorkDomains;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkDomains;

public class WorkDomainConfiguration : IEntityTypeConfiguration<WorkDomain>
{
    public void Configure(EntityTypeBuilder<WorkDomain> entity)
    {
        entity.ToTable("WORK_DOMAIN", table =>
        {
            // A shared service needs SLA.
            table.HasCheckConstraint("CK_WORK_DOMAIN_SharedNeedsSla", "[IsSharedService] = 0 OR [SlaEnabled] = 1");
            // SLA and automatic closing count working days, so they need a calendar.
            table.HasCheckConstraint("CK_WORK_DOMAIN_NeedsCalendar", "([SlaEnabled] = 0 AND [AutoCloseResolvedAfterDays] IS NULL) OR [CalendarId] IS NOT NULL");
        });
        entity.HasKey(e => e.WorkDomainId);

        entity.HasIndex(e => e.Code, "UQ_WORK_DOMAIN_Code").IsUnique();
        entity.HasIndex(e => e.OwnerDepartmentId, "UQ_WORK_DOMAIN_OwnerDepartmentId").IsUnique();

        entity.Property(e => e.Code).HasMaxLength(20).IsUnicode(false);
        entity.Property(e => e.NameEn).HasMaxLength(150);
        entity.Property(e => e.NameAr).HasMaxLength(150);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        // Two columns, so CompanyId is always the company of the department.
        entity.HasOne(e => e.OwnerDepartment).WithMany()
            .HasForeignKey(e => new { e.OwnerDepartmentId, e.CompanyId })
            .HasPrincipalKey(p => new { p.DepartmentId, p.CompanyId })
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_DOMAIN_OwnerDepartment");

        entity.HasOne(e => e.Company).WithMany()
            .HasForeignKey(e => e.CompanyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_DOMAIN_Company");

        entity.HasOne(e => e.Calendar).WithMany()
            .HasForeignKey(e => e.CalendarId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_DOMAIN_Calendar");
    }
}
