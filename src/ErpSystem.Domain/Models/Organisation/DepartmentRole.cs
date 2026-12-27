using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Organisation;

// Table HR_DEPARTMENT_ROLE: who manages or supervises a department, and in which period.
// A new manager closes the old row (ValidTo) and adds a new one, so the history stays.
public class DepartmentRole : AuditableEntity
{
    public int DepartmentRoleId { get; set; }
    public int DepartmentId { get; set; }
    public int EmployeeId { get; set; }
    public bool IsManager { get; set; }
    public bool IsSupervisor { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }   // null = current

    public Department Department { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
