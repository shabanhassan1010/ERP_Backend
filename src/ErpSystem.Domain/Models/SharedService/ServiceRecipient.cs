using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;

namespace ErpSystem.Domain.Models.SharedService;

// Table SERVICE_RECIPIENT: a company that is served: one of the group, or an external client.
public class ServiceRecipient : AuditableEntity
{
    public int ServiceRecipientId { get; set; }
    public int? LinkedCompanyId { get; set; }   // null = external client
    public string NameEn { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public Company? LinkedCompany { get; set; }
    public ICollection<ServiceAgreement> Agreements { get; set; } = new List<ServiceAgreement>();
}
