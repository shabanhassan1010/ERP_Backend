using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;

namespace ErpSystem.Domain.Models.WorkItems;

// Table TASK_DEPENDENCY: task B can't start until task A is finished.
public class TaskDependency : AuditableEntity
{
    public long PredecessorTaskId { get; set; }   // must finish first
    public long SuccessorTaskId { get; set; }   // waits for it
    public TaskDependencyType DependencyType { get; set; }

    public WorkTask PredecessorTask { get; set; } = null!;
    public WorkTask SuccessorTask { get; set; } = null!;
    public Employee CreatedByEmployee { get; set; } = null!;
}
