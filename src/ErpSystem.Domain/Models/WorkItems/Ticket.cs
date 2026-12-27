using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.SharedService;
using ErpSystem.Domain.Models.Sla;
using ErpSystem.Domain.Models.Teams;
using ErpSystem.Domain.Models.WorkDomains;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.WorkItems;

// Table TICKET: what only a ticket has. The rest is in its WORK_ITEM row, with the same id.
public class Ticket : AuditableEntity
{
    public long WorkItemId { get; set; }
    public ItemKind ItemKind { get; private set; } = ItemKind.Ticket;   // always Ticket
    public int WorkDomainId { get; set; }   // same as in WORK_ITEM. The database keeps them equal
    public int TicketTypeId { get; set; }
    public int CategoryId { get; set; }
    public int RequesterEmployeeId { get; set; }   // who needs the help
    public int RequesterDepartmentId { get; set; }   // as it was when the ticket was opened
    public int RequesterCompanyId { get; set; }   // as it was when the ticket was opened
    public int? ServiceRecipientId { get; set; }   // the company it is served for
    public int? ResponsibleTeamId { get; set; }   // null = not routed yet
    public int? AccountableEmployeeId { get; set; }   // null = still in a queue
    public DateTime? FirstRespondedAt { get; set; }   // stops the SLA response clock
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }

    public WorkItem WorkItem { get; set; } = null!;
    public WorkDomain WorkDomain { get; set; } = null!;
    public TicketType TicketType { get; set; } = null!;
    public WorkCategory Category { get; set; } = null!;
    public Employee Requester { get; set; } = null!;
    public Department RequesterDepartment { get; set; } = null!;
    public Company RequesterCompany { get; set; } = null!;
    public ServiceRecipient? ServiceRecipient { get; set; }
    public Team? ResponsibleTeam { get; set; }
    public Employee? AccountableEmployee { get; set; }
    public ICollection<WorkTask> Tasks { get; set; } = new List<WorkTask>();
    public TicketSla? Sla { get; set; }
    public TicketEvaluation? Evaluation { get; set; }   // null = not rated yet
}
