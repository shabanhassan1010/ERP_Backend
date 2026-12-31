namespace ErpSystem.Application.Features.Me;

// The name of each page, the same word in the API and in Angular. Never rename one: the screen would stop showing its page.
public static class PageKeys
{
    public const string Profile = "profile";
    public const string Dashboard = "dashboard";         // numbers, different for each role and position
    public const string Tickets = "tickets";
    public const string People = "people";               // employees and departments
    public const string Teams = "teams";                 // the teams of a department
    public const string Users = "users";                 // logins and their roles
    public const string WorkDomains = "work-domains";    // which departments offer a service
}
