using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.WorkItems;

namespace ErpSystem.Domain.Models.Collaboration;

// Table USER_NOTIFICATION: the bell: one row per person told.
public class UserNotification
{
    public long UserNotificationId { get; set; }
    public Guid UserId { get; set; }
    public long OutboxId { get; set; }   // the message it was made from
    public long? WorkItemId { get; set; }   // the item it opens
    public string? PageKey { get; set; }   // the page it opens when there is no item
    public long? RecordId { get; set; }   // the record on that page
    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }   // null = unread

    public ApplicationUser User { get; set; } = null!;
    public OutboxMessage OutboxMessage { get; set; } = null!;
    public WorkItem? WorkItem { get; set; }
}
