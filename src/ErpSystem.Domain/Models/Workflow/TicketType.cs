using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Domain.Models.Workflow;

// Table TICKET_TYPE: Issue, Request, Enquiry, per domain.
public class TicketType : AuditableEntity
{
    public int TicketTypeId { get; set; }
    public int WorkDomainId { get; set; }
    public string Code { get; set; } = string.Empty;   // ISSUE, REQUEST, ENQUIRY
    public string NameEn { get; set; } = string.Empty;

    public WorkDomain WorkDomain { get; set; } = null!;
}
