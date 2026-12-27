using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;

namespace ErpSystem.Domain.Models.WorkItems;

// Table WORK_ITEM_LINK: a link between two items, for information only.
public class WorkItemLink : AuditableEntity
{
    public long FromWorkItemId { get; set; }
    public long ToWorkItemId { get; set; }
    public WorkItemLinkType LinkType { get; set; }

    public WorkItem FromWorkItem { get; set; } = null!;
    public WorkItem ToWorkItem { get; set; } = null!;
    public Employee CreatedByEmployee { get; set; } = null!;
}
