using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.SharedService;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.WorkItems;

// Table PROJECT: what only a project has. The rest is in its WORK_ITEM row, with the same id.
public class Project : AuditableEntity
{
    public long WorkItemId { get; set; }
    public ItemKind ItemKind { get; private set; } = ItemKind.Project;   // always Project
    public int ProjectTypeId { get; set; }
    public int OwnerDepartmentId { get; set; }   // the one accountable department
    public int ProjectManagerEmployeeId { get; set; }
    public long? SourceTicketId { get; set; }   // the ticket it came from. One project per ticket
    public int? ServiceRecipientId { get; set; }   // who it is for. Null = the department itself
    public DateOnly PlannedStart { get; set; }
    public DateOnly PlannedEnd { get; set; }
    public DateOnly? ActualStart { get; set; }
    public DateOnly? ActualEnd { get; set; }
    public decimal ProgressPercent { get; set; }   // closed tasks / (all - cancelled) x 100

    public WorkItem WorkItem { get; set; } = null!;
    public ProjectType ProjectType { get; set; } = null!;
    public Department OwnerDepartment { get; set; } = null!;
    public Employee ProjectManager { get; set; } = null!;
    public Ticket? SourceTicket { get; set; }
    public ServiceRecipient? ServiceRecipient { get; set; }
    public ICollection<WorkTask> Tasks { get; set; } = new List<WorkTask>();
    public ICollection<ProjectParticipant> Participants { get; set; } = new List<ProjectParticipant>();
    public ICollection<ProjectMember> Members { get; set; } = new List<ProjectMember>();
}
