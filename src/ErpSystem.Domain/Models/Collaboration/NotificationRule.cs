using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Domain.Models.Collaboration;

// Table NOTIFICATION_RULE: who is told what, per domain, as data and not as code.
public class NotificationRule : AuditableEntity
{
    public int NotificationRuleId { get; set; }
    public int WorkDomainId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string RecipientRole { get; set; } = string.Empty;   // REQUESTER, ASSIGNEE, KEY_PERSON_OF_TEAM ...
    public NotificationChannel Channel { get; set; }
    public bool IsEnabled { get; set; } = true;   // false = muted for the whole domain

    public WorkDomain WorkDomain { get; set; } = null!;
}
