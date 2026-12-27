using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.WorkItems;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.Sla;

// Table APPROVAL_REQUEST: holds a move that needs approval until someone decides.
public class ApprovalRequest : AuditableEntity
{
    public long ApprovalRequestId { get; set; }
    public long WorkItemId { get; set; }
    public int TransitionId { get; set; }
    public int StepNo { get; set; }
    public int ApproverEmployeeId { get; set; }   // who must decide
    public DecisionStatus Decision { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? Comment { get; set; }

    public WorkItem WorkItem { get; set; } = null!;
    public WorkflowTransition Transition { get; set; } = null!;
    public Employee Approver { get; set; } = null!;
}
