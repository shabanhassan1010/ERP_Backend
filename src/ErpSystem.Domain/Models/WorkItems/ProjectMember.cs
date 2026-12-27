using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;

namespace ErpSystem.Domain.Models.WorkItems;

// Table PROJECT_MEMBER: people with a role in the project but no tasks: a sponsor, a coordinator.
public class ProjectMember : AuditableEntity
{
    public int ProjectMemberId { get; set; }
    public long ProjectId { get; set; }
    public int EmployeeId { get; set; }
    public ProjectMemberRole Role { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime? ValidTo { get; set; }   // null = current

    public Project Project { get; set; } = null!;
    public Employee Employee { get; set; } = null!;
}
