using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.Teams;

namespace ErpSystem.Domain.Models.WorkItems;

// Table TASK: a piece of work for one person: alone, from a ticket, or inside a project.
// The class is WorkTask because Task is already a type of C#.
public class WorkTask : AuditableEntity
{
    public long WorkItemId { get; set; }
    public ItemKind ItemKind { get; private set; } = ItemKind.Task;   // always Task
    public long? TicketId { get; set; }   // the ticket it came from
    public long? ProjectId { get; set; }   // the project it belongs to
    public int? TeamId { get; set; }
    public int? AssigneeEmployeeId { get; set; }   // null = in the queue of the team
    public bool IsMandatory { get; set; }   // must finish before its ticket or project
    public DateOnly? StartDate { get; set; }
    public DateOnly? DueDate { get; set; }
    public decimal? EstimatedHours { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int SortOrder { get; set; }   // position on the board

    public WorkItem WorkItem { get; set; } = null!;
    public Ticket? Ticket { get; set; }
    public Project? Project { get; set; }
    public Team? Team { get; set; }
    public Employee? Assignee { get; set; }
    public ICollection<TaskDependency> Predecessors { get; set; } = new List<TaskDependency>();
    public ICollection<TaskDependency> Successors { get; set; } = new List<TaskDependency>();
}
