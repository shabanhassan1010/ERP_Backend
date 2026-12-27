using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;

namespace ErpSystem.Domain.Models.Teams;

// Table TEAM: a working group inside a department. An employee can be in many teams or none.
public class Team : AuditableEntity
{
    public int TeamId { get; set; }
    public int DepartmentId { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }   // false until the team has a Key Person
    public DateTime? DeactivatedAt { get; set; }
    public int? DeactivatedBy { get; set; }
    public string? DeactivationReason { get; set; }
    public byte[] RowVersion { get; set; } = [];   // changes on every save, so two people can't overwrite each other

    public Department Department { get; set; } = null!;
    public Employee? DeactivatedByEmployee { get; set; }
    public ICollection<TeamMember> Members { get; set; } = new List<TeamMember>();
    public ICollection<TeamEvent> Events { get; set; } = new List<TeamEvent>();
}
