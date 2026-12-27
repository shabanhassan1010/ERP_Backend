using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;

namespace ErpSystem.Domain.Models.WorkDomains;

// Table WORK_DOMAIN_STAFF: roles inside a work domain that HR does not hold: triage, admin, viewer.
// Managers and supervisors are in HR_DEPARTMENT_ROLE.
public class WorkDomainStaff : AuditableEntity
{
    public int WorkDomainStaffId { get; set; }
    public int WorkDomainId { get; set; }
    public int EmployeeId { get; set; }
    public WorkDomainRole Role { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }   // null = current

    public WorkDomain WorkDomain { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
