using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.WorkItems;

// Table WORK_ITEM_STATUS_HISTORY: one row per period an item spent in a status.
public class WorkItemStatusHistory : AuditableEntity
{
    public long StatusHistoryId { get; set; }
    public long WorkItemId { get; set; }
    public int StatusId { get; set; }
    public StatusCategoryCode StatusCategoryId { get; set; }
    public DateTime EnteredAt { get; set; }
    public DateTime? ExitedAt { get; set; }   // null = current status
    public int? EnteredBy { get; set; }   // null = the system
    public int? ReasonItemId { get; set; }
    public string? Reason { get; set; }
    public int? DurationSeconds { get; set; }   // filled when the period ends

    public WorkItem WorkItem { get; set; } = null!;
    public WorkflowStatus Status { get; set; } = null!;
    public StatusCategory StatusCategory { get; set; } = null!;
    public Employee? EnteredByEmployee { get; set; }
    public ReasonItem? ReasonItem { get; set; }
}
