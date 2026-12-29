namespace ErpSystem.Application.Features.Notifications;

// Saved in OUTBOX_MESSAGE.MessageType, and the screen reads it. Never rename one: the old rows keep the old word.
public static class NotificationTypes
{
    public const string NewEmployee = "NEW_EMPLOYEE";   // to the managers of the department
    public const string NeedsLogin = "NEEDS_LOGIN";     // to the system admins
    public const string Welcome = "WELCOME";            // to the new employee
}
