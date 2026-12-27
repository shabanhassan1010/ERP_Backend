using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Sla;

// Table SLA_CALENDAR_HOLIDAY: the holidays of a calendar.
public class SlaCalendarHoliday : AuditableEntity
{
    public int CalendarId { get; set; }
    public DateOnly HolidayDate { get; set; }
    public string Name { get; set; } = string.Empty;

    public SlaCalendar Calendar { get; set; } = null!;
}
