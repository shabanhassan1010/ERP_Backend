namespace ErpSystem.Application.Features.Notifications;

// Saved in OUTBOX_MESSAGE.MessageType, and the screen reads it. Never rename one: the old rows keep the old word.
public static class NotificationTypes
{
    public const string NewEmployee = "NEW_EMPLOYEE";   // to the managers of the department
    public const string NeedsLogin = "NEEDS_LOGIN";     // to the system admins
    public const string PositionChanged = "POSITION_CHANGED";   // to the person who has a new job title
    public const string Transferred = "TRANSFERRED";    // to the person who works in another department now
    public const string CompanyOwner = "COMPANY_OWNER"; // to the new owner of a company
    public const string NewReport = "NEW_REPORT";       // to a manager: somebody reports to you now
    public const string ManagerChanged = "MANAGER_CHANGED";     // to an employee: you report to somebody else now
    public const string TeamMemberAdded = "TEAM_MEMBER_ADDED";   // to the person
    public const string TeamMemberRemoved = "TEAM_MEMBER_REMOVED";   // to the person
    public const string TeamDeactivated = "TEAM_DEACTIVATED";    // to everybody who was in the team
    public const string KeyPersonChanged = "KEY_PERSON_CHANGED"; // to the new and to the old Key Person of a team
    public const string KeyPersonMissing = "KEY_PERSON_MISSING"; // to the manager and the supervisors of the department
    public const string ServiceRoleGiven = "DOMAIN_ROLE";         // to the person: setup admin, triage or viewer
    public const string ServiceRoleEnded = "DOMAIN_ROLE_ENDED";   // to the person
    public const string SetupAdminMissing = "SETUP_ADMIN_MISSING";   // to the manager of the department
    public const string LoginStillDisabled = "LOGIN_STILL_DISABLED";   // to the admins: somebody came back
    public const string Welcome = "WELCOME";            // to the new employee
}
