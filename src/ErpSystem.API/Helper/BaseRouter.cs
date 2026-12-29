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
    public static class MeRouter
    {
        public const string Base = Rule + "/me";
        public const string Access = Base + "/access";
    }
}
