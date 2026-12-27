using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;

namespace ErpSystem.Domain.Models.Teams;

// Table TEAM_EVENT: what happened to the team itself. Rows are only added.
public class TeamEvent : AuditableEntity
{
    public long TeamEventId { get; set; }
    public int TeamId { get; set; }
    public string EventType { get; set; } = string.Empty;   // CREATED, RENAMED, ACTIVATED ...
    public int? ActorEmployeeId { get; set; }   // null = the system
    public DateTime OccurredAt { get; set; }
    public string? DataJson { get; set; }   // what changed, before and after

    public Team Team { get; set; } = null!;
    public Employee? ActorEmployee { get; set; }
}
