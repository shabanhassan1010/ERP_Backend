using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.WorkItems;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.Sla;

// Table TICKET_EVALUATION: the requester's rating, at most one per ticket. It closes the ticket.
public class TicketEvaluation : AuditableEntity
{
    public long TicketEvaluationId { get; set; }
    public long TicketId { get; set; }
    public byte Stars { get; set; }   // 1 to 5
    public int? ReasonItemId { get; set; }   // required for 3 stars or less
    public string? Comment { get; set; }
    public int EvaluatorEmployeeId { get; set; }
    public DateTime EvaluatedAt { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public ReasonItem? ReasonItem { get; set; }
    public Employee Evaluator { get; set; } = null!;
}
