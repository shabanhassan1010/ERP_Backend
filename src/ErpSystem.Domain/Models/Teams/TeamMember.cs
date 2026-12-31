using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;

namespace ErpSystem.Domain.Models.Teams;

// Table TEAM_MEMBER: who is in which team, in which role, and since when.
// Each row is one period. A change closes the row and adds a new one, so the table is its own history.
public class TeamMember : AuditableEntity
{
    public int TeamMemberId { get; set; }
    public int TeamId { get; set; }
    public int EmployeeId { get; set; }   // someone of the same department
    public TeamRoleCode Role { get; set; }
    public bool CanAssign { get; set; }   // may also give out the work of the team
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }   // null = current
    public int? AddedBy { get; set; }
    public int? EndedBy { get; set; }
    public MembershipEndReason? EndReason { get; set; }

    // The row stays as history. A new role is a new row.
    public void End(DateTime at, int? endedBy, MembershipEndReason reason)
    {
        ValidTo = at;
        EndedBy = endedBy;
        EndReason = reason;
    }

    public Team Team { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
    public TeamRole TeamRole { get; set; } = null!;
    public Employee? AddedByEmployee { get; set; }
    public Employee? EndedByEmployee { get; set; }
}
