using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.WorkItems;

namespace ErpSystem.Domain.Models.Collaboration;

// Table WORK_ITEM_WORK_DONE: the steps that were really done on a ticket or a task, one row per step.
public class WorkItemWorkDone : AuditableEntity
{
    public long WorkDoneId { get; set; }
    public long WorkItemId { get; set; }
    public string Description { get; set; } = string.Empty;
    public int DoneBy { get; set; }
    public DateTime DoneAt { get; set; }

    public WorkItem WorkItem { get; set; } = null!;
    public Employee DoneByEmployee { get; set; } = null!;
}
