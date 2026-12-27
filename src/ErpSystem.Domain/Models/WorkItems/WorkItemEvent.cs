using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.WorkItems;

// Table WORK_ITEM_EVENT: the activity log of an item, shown on its History tab. Rows are only added.
public class WorkItemEvent : AuditableEntity
{
    public long EventId { get; set; }
    public long WorkItemId { get; set; }
    public string EventType { get; set; } = string.Empty;   // CREATED, ROUTED, ASSIGNED, STATUS_CHANGED ...
    public Guid? ActorUserId { get; set; }   // null = the system
    public DateTime OccurredAt { get; set; }
    public string? Reason { get; set; }
    public string? DataJson { get; set; }   // what changed, before and after

    public WorkItem WorkItem { get; set; } = null!;
    public ApplicationUser? ActorUser { get; set; }
}
