using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.Teams;

namespace ErpSystem.Domain.Models.WorkItems;

// Table PROJECT_PARTICIPANT: the departments and teams that take part in a project: one owner, any number of contributors.
public class ProjectParticipant : AuditableEntity
{
    public int ProjectParticipantId { get; set; }
    public long ProjectId { get; set; }
    public int DepartmentId { get; set; }
    public int? TeamId { get; set; }   // null = the whole department
    public ParticipationRole ParticipationRole { get; set; }
    public int AddedBy { get; set; }
    public DateTime AddedAt { get; set; }
    public DateTime? RemovedAt { get; set; }   // null = still taking part

    public Project Project { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public Team? Team { get; set; }
    public Employee AddedByEmployee { get; set; } = null!;
}
