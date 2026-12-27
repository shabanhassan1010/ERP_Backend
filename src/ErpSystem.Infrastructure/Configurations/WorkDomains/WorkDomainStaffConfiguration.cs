using ErpSystem.Domain.Models.WorkDomains;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.WorkDomains;

public class WorkDomainStaffConfiguration : IEntityTypeConfiguration<WorkDomainStaff>
{
    public void Configure(EntityTypeBuilder<WorkDomainStaff> entity)
    {
        entity.ToTable("WORK_DOMAIN_STAFF");
        entity.HasKey(e => e.WorkDomainStaffId);

        // Many old rows, but one current row for the same person and role.
        entity.HasIndex(e => new { e.WorkDomainId, e.EmployeeId, e.Role }, "UX_WORK_DOMAIN_STAFF_OneCurrentRole")
            .IsUnique()
            .HasFilter("[ValidTo] IS NULL");

        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.WorkDomain).WithMany(p => p.Staff)
            .HasForeignKey(e => e.WorkDomainId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_DOMAIN_STAFF_WorkDomain");

        entity.HasOne(e => e.Employee).WithMany()
            .HasForeignKey(e => e.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_WORK_DOMAIN_STAFF_Employee");
    }
}
