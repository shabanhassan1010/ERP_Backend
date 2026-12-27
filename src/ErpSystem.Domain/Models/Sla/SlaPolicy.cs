using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Domain.Models.Sla;

// Table SLA_POLICY: a named set of targets. It says how long, not on which days: the days are in the calendar.
public class SlaPolicy : AuditableEntity
{
    public int SlaPolicyId { get; set; }
    public int WorkDomainId { get; set; }
    public string Name { get; set; } = string.Empty;
    public bool IsDefault { get; set; }   // one per domain

    public WorkDomain WorkDomain { get; set; } = null!;
    public ICollection<SlaTarget> Targets { get; set; } = new List<SlaTarget>();
}
