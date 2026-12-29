using ErpSystem.Domain.Models.Organisation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Organisation;

public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> entity)
    {
        #region Table and checks
        entity.ToTable("HR_EMPLOYEE", table =>
            // The owner (1) reports to nobody. Everyone else reports to someone in a higher position.
            table.HasCheckConstraint("CK_HR_EMPLOYEE_ReportingLine",
                "([PositionLevel] = 1 AND [ManagerEmployeeId] IS NULL AND [ManagerLevel] IS NULL) OR " +
                "([PositionLevel] > 1 AND [ManagerEmployeeId] IS NOT NULL AND [ManagerLevel] IS NOT NULL AND [ManagerLevel] < [PositionLevel])"));
        entity.HasKey(e => e.EmployeeId);
        #endregion

        #region Indexes
        entity.HasIndex(e => e.EmployeeCode, "UQ_HR_EMPLOYEE_EmployeeCode").IsUnique();

        // One login belongs to one employee. The filter lets many employees have no login.
        entity.HasIndex(e => e.UserId, "UX_HR_EMPLOYEE_UserId")
            .IsUnique()
            .HasFilter("[UserId] IS NOT NULL");

        // One active owner for each company.
        entity.HasIndex(e => e.CompanyId, "UX_HR_EMPLOYEE_OneOwnerPerCompany")
            .IsUnique()
            .HasFilter("[PositionLevel] = 1 AND [IsActive] = 1");
        entity.HasIndex(e => e.CompanyId, "IX_HR_EMPLOYEE_CompanyId");

        // ReportingLineKeys points at these two pairs.
        entity.HasIndex(e => new { e.EmployeeId, e.PositionLevel }, "UQ_HR_EMPLOYEE_Id_PositionLevel").IsUnique();
        entity.HasIndex(e => new { e.EmployeeId, e.CompanyId }, "UQ_HR_EMPLOYEE_Id_CompanyId").IsUnique();
        #endregion

        #region Columns
        entity.Property(e => e.EmployeeCode).HasMaxLength(50).IsUnicode(false);   // company code (20) + department code (20) + number
        entity.Property(e => e.NameEn).HasMaxLength(150);
        entity.Property(e => e.NameAr).HasMaxLength(150);
        entity.Property(e => e.Email).HasMaxLength(256).IsUnicode(false);
        entity.Property(e => e.IsActive).HasDefaultValue(true);
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        // Only a manager (2) gets a value here. stored: true, because a foreign key can't use an unsaved column.
        entity.Property(e => e.OwnerCompanyId)
            .HasComputedColumnSql("CASE WHEN [PositionLevel] = 2 THEN [CompanyId] END", stored: true);
        #endregion

        #region Relations
        entity.HasOne(e => e.Company).WithMany(p => p.Employees)
            .HasForeignKey(e => e.CompanyId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_EMPLOYEE_Company");

        entity.HasOne(e => e.Department).WithMany(p => p.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_EMPLOYEE_Department");

        entity.HasOne(e => e.JobTitle).WithMany(p => p.Employees)
            .HasForeignKey(e => e.JobTitleId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_EMPLOYEE_JobTitle");

        entity.HasOne(e => e.Manager).WithMany(p => p.DirectReports)
            .HasForeignKey(e => e.ManagerEmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_EMPLOYEE_Manager");

        // One to one: a login has at most one employee.
        entity.HasOne(e => e.User).WithOne(p => p.Employee)
            .HasForeignKey<Employee>(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_EMPLOYEE_User");
        #endregion

        // Three more foreign keys, of two columns each, are in DBContext/ReportingLineKeys.cs. It says why.
    }
}
