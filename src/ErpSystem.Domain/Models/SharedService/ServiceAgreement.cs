using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Sla;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Domain.Models.SharedService;

// Table SERVICE_AGREEMENT: which department serves which company, and on which terms.
// Without an active row the ticket is refused.
public class ServiceAgreement : AuditableEntity
{
    public int AgreementId { get; set; }
    public int WorkDomainId { get; set; }   // the department that serves
    public int ServiceRecipientId { get; set; }
    public int SlaPolicyId { get; set; }
    public int CalendarId { get; set; }   // the days and hours promised to this company
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidTo { get; set; }   // null = open-ended

    public WorkDomain WorkDomain { get; set; } = null!;
    public ServiceRecipient ServiceRecipient { get; set; } = null!;
    public SlaPolicy SlaPolicy { get; set; } = null!;
    public SlaCalendar Calendar { get; set; } = null!;
    public ICollection<ServiceAgreementRule> Rules { get; set; } = new List<ServiceAgreementRule>();
}
