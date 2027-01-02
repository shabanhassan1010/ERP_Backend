using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Me;

// Which pages a person has. This is for the menu only: each endpoint has its own [Authorize], and that is the real lock.
// It depends on the login role. The dashboard also depends on the position, and the teams depend only on the position and on being in one.
public static class PageList
{
    public static List<string> For(IReadOnlyCollection<string> roles, PositionLevel? position, bool isInATeam, bool hasWorkDomain)
    {
        var pages = new List<string> { PageKeys.Profile };   // everyone has it

        var isSystemAdmin = roles.Contains(nameof(AppRole.SystemAdmin));
        var isHrAdmin = roles.Contains(nameof(AppRole.HrAdmin));

        if (isSystemAdmin || isHrAdmin || position < PositionLevel.Employee)   // a smaller number is a higher position. null < anything is false
            pages.Add(PageKeys.Dashboard);

        // The system admin has no tickets, unless they are an employee too.
        if (roles.Contains(nameof(AppRole.Employee)))
            pages.Add(PageKeys.Tickets);

        if (isHrAdmin || isSystemAdmin)
            pages.Add(PageKeys.People);

        // The manager and the supervisors, each for their own department. A member only looks at the teams they are in.
        if (isInATeam || position is PositionLevel.Manager or PositionLevel.Supervisor)
            pages.Add(PageKeys.Teams);

        if (isSystemAdmin)
            pages.Add(PageKeys.Users);

        // The system admin: every department. The manager and the setup admin: their own, when it offers a service.
        if (isSystemAdmin || hasWorkDomain)
            pages.Add(PageKeys.WorkDomains);

        return pages;
    }

    // The first page after sign-in.
    public static string HomeOf(List<string> pages) => pages.Contains(PageKeys.Dashboard) ? PageKeys.Dashboard : PageKeys.Profile;
}
