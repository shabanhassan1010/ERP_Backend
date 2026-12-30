using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Organisation;

// Table HR_EMPLOYEE_TRANSFER: one row each time a person moves to another department. It keeps the old code, so a search still finds the person.
public class EmployeeTransfer : AuditableEntity
{
    public int EmployeeTransferId { get; set; }
    public int EmployeeId { get; set; }
    public string OldEmployeeCode { get; set; } = string.Empty;   // e.g. AK-HR-002. Nobody else ever gets it
    public int FromDepartmentId { get; set; }
    public int ToDepartmentId { get; set; }
    public DateOnly TransferredOn { get; set; }   // the first day in the new department. HR types it, today or before

    public Employee Employee { get; set; } = null!;
    public Department FromDepartment { get; set; } = null!;
    public Department ToDepartment { get; set; } = null!;
}
