using ErpSystem.Application.Features.WorkDomains.DTOs;

namespace ErpSystem.Application.Features.WorkDomains;

// What must be there before the department can open.
// TODO with the setup of statuses and categories: the full rules (one first status, every ticket can reach the end, one default priority), and the button "Open".
public static class SetupChecklist
{
    public static List<ChecklistItemResponse> Make(WorkDomainSetup setup, bool ticketsEnabled)
    {
        var items = new List<ChecklistItemResponse>
        {
            Item("PEOPLE", "Somebody can do the work: an active team with a member, or a supervisor", setup.HasPeople),
            Item("SETUP_ADMIN", "A setup admin", setup.HasSetupAdmin),
            Item("STATUSES", "Statuses, and the moves between them", setup.HasStatuses),
            Item("PRIORITIES", "Priorities", setup.HasPriorities)
        };
        if (ticketsEnabled)
            items.Add(Item("CATEGORIES", "At least one category and one ticket type", setup.HasCategories));
        return items;
    }

    private static ChecklistItemResponse Item(string key, string text, bool isDone) => new() { Key = key, Text = text, IsDone = isDone };
}
