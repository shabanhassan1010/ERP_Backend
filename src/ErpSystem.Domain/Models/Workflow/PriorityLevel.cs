using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Workflow;

// Table LKP_PRIORITY_LEVEL: the four fixed levels. The SLA targets use the level.
public class PriorityLevel : AuditableEntity
{
    public PriorityLevelCode PriorityLevelId { get; set; }
    public string Code { get; set; } = string.Empty;
    public byte Rank { get; set; }
}
