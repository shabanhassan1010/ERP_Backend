using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkItems;

namespace ErpSystem.Domain.Models.Sla;

// Table TICKET_SLA: the SLA clock of one ticket. A department without SLA has no row here.
public class TicketSla : AuditableEntity
{
    public long TicketId { get; set; }
    public int SlaPolicyId { get; set; }   // copied when the ticket is opened, so a later change does not touch it
    public int CalendarId { get; set; }   // copied from the agreement, or from the domain
    public DateTime ResponseDueAt { get; set; }
    public DateTime ResolutionDueAt { get; set; }   // moves forward when the ticket is on hold
    public int PausedMinutes { get; set; }   // working minutes on hold
    public bool ResponseBreached { get; set; }
    public bool ResolutionBreached { get; set; }
    public DateTime? StoppedAt { get; set; }
    public SlaStopReason? StopReason { get; set; }

    public Ticket Ticket { get; set; } = null!;
    public SlaPolicy SlaPolicy { get; set; } = null!;
    public SlaCalendar Calendar { get; set; } = null!;
}
