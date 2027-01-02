namespace ErpSystem.API.Helper;

// Every address of the API in one place.
public static class BaseRouter
{
    private const string Rule = "api/v1";

    public static class AuthRouter
    {
        public const string Base = Rule + "/auth";
        public const string Login = Base + "/login";
        public const string Refresh = Base + "/refresh";
        public const string Logout = Base + "/logout";
        public const string ChangePassword = Base + "/change-password";
    }

    // "me" = the person who is signed in
    public static class DashboardRouter
    {
        public const string Base = Rule + "/dashboard";
        public const string Department = Base + "/departments/{id:int}";
    }

    public static class MeRouter
    {
        public const string Base = Rule + "/me";
        public const string Access = Base + "/access";
        public const string Profile = Base + "/profile";
        public const string Notifications = Base + "/notifications";
        public const string UnreadCount = Notifications + "/unread-count";
        public const string ReadNotification = Notifications + "/{id:long}/read";
        public const string ReadAllNotifications = Notifications + "/read-all";
    }

    public static class UserRouter
    {
        public const string Base = Rule + "/users";
        public const string Id = Base + "/{id:guid}";
        public const string Employee = Id + "/employee";
        public const string Roles = Id + "/roles";
        public const string ResetPassword = Id + "/reset-password";
        public const string Disable = Id + "/disable";
        public const string Enable = Id + "/enable";
        public const string HrAdmin = Base + "/hr-admin";
    }

    public static class CompanyRouter
    {
        public const string Base = Rule + "/companies";
        public const string Id = Base + "/{id:int}";
        public const string Activate = Id + "/activate";
        public const string Deactivate = Id + "/deactivate";
        public const string OwnerChange = Id + "/owner-change";
        public const string Owner = Id + "/owner";
    }

    public static class BranchRouter
    {
        public const string Base = Rule + "/branches";
        public const string Id = Base + "/{id:int}";
        public const string Activate = Id + "/activate";
        public const string Deactivate = Id + "/deactivate";
    }

    public static class DepartmentRouter
    {
        public const string Base = Rule + "/departments";
        public const string Id = Base + "/{id:int}";
        public const string Activate = Id + "/activate";
        public const string Deactivate = Id + "/deactivate";
    }

    public static class JobTitleRouter
    {
        public const string Base = Rule + "/job-titles";
        public const string Id = Base + "/{id:int}";
        public const string Activate = Id + "/activate";
        public const string Deactivate = Id + "/deactivate";
    }

    public static class EmployeeRouter
    {
        public const string Base = Rule + "/employees";
        public const string Id = Base + "/{id:int}";
        public const string PositionChange = Id + "/position-change";
        public const string Position = Id + "/position";
        public const string Transfer = Id + "/transfer";
        public const string Leaving = Id + "/leaving";
        public const string Deactivate = Id + "/deactivate";
        public const string Returning = Id + "/returning";
        public const string Activate = Id + "/activate";
        public const string PossibleManagers = Base + "/possible-managers";
    }

    public static class TeamRouter
    {
        public const string Base = Rule + "/teams";
        public const string Id = Base + "/{id:int}";
        public const string PossibleMembers = Id + "/possible-members";
        public const string Members = Id + "/members";
        public const string RemoveMember = Members + "/{employeeId:int}/remove";
        public const string KeyPerson = Id + "/key-person";
        public const string Activate = Id + "/activate";
        public const string Deactivate = Id + "/deactivate";
    }

    // A department that offers a service
    public static class WorkDomainRouter
    {
        public const string Base = Rule + "/work-domains";
        public const string Id = Base + "/{id:int}";
        public const string PossibleStaff = Id + "/possible-staff";
        public const string Staff = Id + "/staff";
        public const string EndStaff = Staff + "/{staffId:int}/end";
    }
}
