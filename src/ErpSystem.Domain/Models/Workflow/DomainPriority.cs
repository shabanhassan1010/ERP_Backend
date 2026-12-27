using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Domain.Models.Workflow;

// Table DOMAIN_PRIORITY: each department's own priority names, each one on a fixed level.
public class DomainPriority : AuditableEntity
{
    public int PriorityId { get; set; }
    public int WorkDomainId { get; set; }
    public PriorityLevelCode PriorityLevelId { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Color { get; set; }   // e.g. #1B66B0
    public bool IsDefault { get; set; }   // one per domain

    public WorkDomain WorkDomain { get; set; } = null!;
    public PriorityLevel PriorityLevel { get; set; } = null!;
}
