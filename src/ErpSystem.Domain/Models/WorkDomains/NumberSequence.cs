using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.WorkDomains;

// Table NUMBER_SEQUENCE: the counters behind IT-T-2026-000123. One row per domain, kind and year.
public class NumberSequence : AuditableEntity
{
    public int WorkDomainId { get; set; }
    public ItemKind ItemKind { get; set; }
    public int Year { get; set; }
    public int NextValue { get; set; }   // the next number to hand out

    public WorkDomain WorkDomain { get; set; } = null!;
}
