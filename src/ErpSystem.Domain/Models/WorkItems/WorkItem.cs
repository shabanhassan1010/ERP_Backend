using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Collaboration;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Sla;
using ErpSystem.Domain.Models.WorkDomains;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.WorkItems;

// Table WORK_ITEM: the shared header of every ticket, task and project in every department.
// Comments, files and history point here, so they are written once for the three kinds.
public class WorkItem : AuditableEntity
{
    public long WorkItemId { get; set; }
    public ItemKind ItemKind { get; set; }   // never changes
    public int WorkDomainId { get; set; }   // whose rules apply. Never changes
    public string ReferenceNo { get; set; } = string.Empty;   // e.g. IT-T-2026-000123
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int StatusId { get; set; }
    public StatusCategoryCode StatusCategoryId { get; set; }   // copy of the category of the status, for fast lists
    public int PriorityId { get; set; }
    public bool IsConfidential { get; set; }
    public Guid CreatedByUserId { get; set; }   // the login that typed it
    public byte[] RowVersion { get; set; } = [];   // changes on every save, so two people can't overwrite each other

    public WorkDomain WorkDomain { get; set; } = null!;
    public WorkflowStatus Status { get; set; } = null!;
    public StatusCategory StatusCategory { get; set; } = null!;
    public DomainPriority Priority { get; set; } = null!;
    public ApplicationUser CreatedByUser { get; set; } = null!;
    public Ticket? Ticket { get; set; }
    public WorkTask? Task { get; set; }
    public Project? Project { get; set; }
    public ICollection<WorkItemAssignment> Assignments { get; set; } = new List<WorkItemAssignment>();
    public ICollection<WorkItemStatusHistory> StatusHistory { get; set; } = new List<WorkItemStatusHistory>();
    public ICollection<WorkItemEvent> Events { get; set; } = new List<WorkItemEvent>();
    public ICollection<WorkItemComment> Comments { get; set; } = new List<WorkItemComment>();
    public ICollection<WorkItemWorkDone> WorkDone { get; set; } = new List<WorkItemWorkDone>();
    public ICollection<WorkItemAttachment> Attachments { get; set; } = new List<WorkItemAttachment>();
    public ICollection<WorkItemWatcher> Watchers { get; set; } = new List<WorkItemWatcher>();
    public ICollection<WorkItemLink> Links { get; set; } = new List<WorkItemLink>();
    public ICollection<ApprovalRequest> ApprovalRequests { get; set; } = new List<ApprovalRequest>();
}