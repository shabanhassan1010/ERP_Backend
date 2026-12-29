using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Me;

// Which pages a person has. This is for the menu only: each endpoint has its own [Authorize], and that is the real lock.
// For now it depends on the login role. The pages of managers, supervisors and teams come with their stories.
public static class PageList
{
    public static List<string> For(IReadOnlyCollection<string> roles)
    {
        var pages = new List<string> { PageKeys.Profile };   // everyone has it

        var isSystemAdmin = roles.Contains(nameof(AppRole.SystemAdmin));
        var isHrAdmin = roles.Contains(nameof(AppRole.HrAdmin));

        // The system admin has no tickets, unless they are an employee too.
        if (roles.Contains(nameof(AppRole.Employee)))
            pages.Add(PageKeys.Tickets);

        if (isHrAdmin || isSystemAdmin)
            pages.Add(PageKeys.People);

        if (isSystemAdmin)
        {
            pages.Add(PageKeys.Users);
            pages.Add(PageKeys.WorkDomains);
        }

        return pages;
    }
}
