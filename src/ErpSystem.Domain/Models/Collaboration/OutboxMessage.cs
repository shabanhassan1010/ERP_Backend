using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkItems;

namespace ErpSystem.Domain.Models.Collaboration;

// Table OUTBOX_MESSAGE: messages saved together with the change, and sent later by a worker.
// So a failed email never cancels the change.
public class OutboxMessage : AuditableEntity
{
    public long OutboxId { get; set; }
    public long? WorkItemId { get; set; }   // null for team or HR messages
    public string MessageType { get; set; } = string.Empty;   // e.g. TICKET_CREATED
    public string PayloadJson { get; set; } = string.Empty;   // who to tell, and the data of the text
    public DateTime? ProcessedAt { get; set; }   // null = not sent yet
    public int Attempts { get; set; }

    public WorkItem? WorkItem { get; set; }
    public ICollection<UserNotification> Notifications { get; set; } = new List<UserNotification>();
}
