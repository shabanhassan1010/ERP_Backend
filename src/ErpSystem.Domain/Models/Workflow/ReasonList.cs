using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Domain.Models.Workflow;

// Table REASON_LIST: lists of reasons by purpose, so they can be counted in reports.
public class ReasonList : AuditableEntity
{
    public int ReasonListId { get; set; }
    public int WorkDomainId { get; set; }
    public string Purpose { get; set; } = string.Empty;   // HOLD, REASSIGN, LOW_RATING, CANCEL, WAIT

    public WorkDomain WorkDomain { get; set; } = null!;
    public ICollection<ReasonItem> Items { get; set; } = new List<ReasonItem>();
}
