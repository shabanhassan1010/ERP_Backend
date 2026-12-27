using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Sla;

// Table SLA_CALENDAR: working days and hours. The SLA counts these minutes only.
public class SlaCalendar : AuditableEntity
{
    public int CalendarId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string WorkingDays { get; set; } = string.Empty;   // e.g. SUN,MON,TUE,WED,THU
    public TimeOnly DayStart { get; set; }
    public TimeOnly DayEnd { get; set; }

    public ICollection<SlaCalendarHoliday> Holidays { get; set; } = new List<SlaCalendarHoliday>();
}
