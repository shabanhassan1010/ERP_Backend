using ErpSystem.Domain.Models.Organisation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ErpSystem.Infrastructure.Configurations.Organisation;

public class EmployeeTransferConfiguration : IEntityTypeConfiguration<EmployeeTransfer>
{
    public void Configure(EntityTypeBuilder<EmployeeTransfer> entity)
    {
        entity.ToTable("HR_EMPLOYEE_TRANSFER", table =>
            table.HasCheckConstraint("CK_HR_EMPLOYEE_TRANSFER_Departments", "[FromDepartmentId] <> [ToDepartmentId]"));
        entity.HasKey(e => e.EmployeeTransferId);

        entity.HasIndex(e => e.OldEmployeeCode, "UQ_HR_EMPLOYEE_TRANSFER_OldEmployeeCode").IsUnique();
        entity.HasIndex(e => e.EmployeeId, "IX_HR_EMPLOYEE_TRANSFER_EmployeeId");

        entity.Property(e => e.OldEmployeeCode).HasMaxLength(50).IsUnicode(false);   // the same as HR_EMPLOYEE.EmployeeCode
        entity.Property(e => e.CreatedAt).HasDefaultValueSql("(sysutcdatetime())");

        entity.HasOne(e => e.Employee).WithMany(p => p.Transfers)
            .HasForeignKey(e => e.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_EMPLOYEE_TRANSFER_Employee");

        entity.HasOne(e => e.FromDepartment).WithMany()
            .HasForeignKey(e => e.FromDepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_EMPLOYEE_TRANSFER_FromDepartment");

        entity.HasOne(e => e.ToDepartment).WithMany()
            .HasForeignKey(e => e.ToDepartmentId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("FK_HR_EMPLOYEE_TRANSFER_ToDepartment");
    }
}
