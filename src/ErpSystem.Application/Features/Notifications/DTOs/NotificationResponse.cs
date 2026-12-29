namespace ErpSystem.Application.Features.Notifications.DTOs;

// One line in the bell.
public class NotificationResponse
{
    public long Id { get; set; }
    public string Type { get; set; } = string.Empty;   // NEW_EMPLOYEE, NEEDS_LOGIN, WELCOME. See NotificationTypes
    public string Title { get; set; } = string.Empty;
    public string? Body { get; set; }
    public string? PageKey { get; set; }   // the page that a click opens. null = nothing to open
    public long? RecordId { get; set; }    // the record on that page
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }  // null = not read yet
}
