using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Workflow;

namespace ErpSystem.Domain.Models.Sla;

// Table SLA_TARGET: the response and resolution minutes for each priority level of a policy.
public class SlaTarget : AuditableEntity
{
    public int SlaTargetId { get; set; }
    public int SlaPolicyId { get; set; }
    public PriorityLevelCode PriorityLevelId { get; set; }
    public SlaMetric Metric { get; set; }
    public int TargetMinutes { get; set; }   // working minutes

    public SlaPolicy SlaPolicy { get; set; } = null!;
    public PriorityLevel PriorityLevel { get; set; } = null!;
}
