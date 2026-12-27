using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.Teams;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.WorkItems;

// Table WORK_ITEM_ASSIGNMENT: who held each ticket or task, who decided and why.
// TICKET and TASK keep a copy of the current row, so the lists stay fast.
public class WorkItemAssignment : AuditableEntity
{
    public long WorkItemAssignmentId { get; set; }
    public long WorkItemId { get; set; }
    public int? TeamId { get; set; }   // team without person = in the queue of the team
    public int? EmployeeId { get; set; }
    public AssignmentType AssignmentType { get; set; }
    public int? AssignedBy { get; set; }   // null = the system
    public DateTime AssignedAt { get; set; }
    public DateTime? EndedAt { get; set; }   // null = current holder
    public int? ReasonItemId { get; set; }
    public string? Reason { get; set; }

    public WorkItem WorkItem { get; set; } = null!;
    public Team? Team { get; set; }
    public Employee? Employee { get; set; }
    public Employee? AssignedByEmployee { get; set; }
    public ReasonItem? ReasonItem { get; set; }
}
