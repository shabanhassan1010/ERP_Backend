using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkItems;

namespace ErpSystem.Domain.Models.Collaboration;

// Table WORK_ITEM_WATCHER: people who are told about an item without being its requester or assignee.
public class WorkItemWatcher : AuditableEntity
{
    public long WorkItemId { get; set; }
    public Guid UserId { get; set; }
    public DateTime AddedAt { get; set; }

    public WorkItem WorkItem { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}
