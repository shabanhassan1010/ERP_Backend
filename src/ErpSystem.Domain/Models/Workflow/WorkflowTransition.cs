using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Workflow;

// Table WORKFLOW_TRANSITION: each allowed move between two statuses, and who may do it. No row = the move is refused.
public class WorkflowTransition : AuditableEntity
{
    public int TransitionId { get; set; }
    public int FromStatusId { get; set; }
    public int ToStatusId { get; set; }
    public string ActionCode { get; set; } = string.Empty;   // START, HOLD, RESOLVE ...
    public string NameEn { get; set; } = string.Empty;   // the text of the button
    public bool RequiresReason { get; set; }
    public int? ReasonListId { get; set; }
    public string AllowedActors { get; set; } = string.Empty;   // Requester, Assignee, KeyPerson ...
    public bool RequiresApproval { get; set; }
    public bool IsActive { get; set; } = true;

    public WorkflowStatus FromStatus { get; set; } = null!;
    public WorkflowStatus ToStatus { get; set; } = null!;
    public ReasonList? ReasonList { get; set; }
}
