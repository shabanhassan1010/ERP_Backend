using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Sla;
using ErpSystem.Domain.Models.Teams;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Domain.Models.Workflow;

// Table WORK_CATEGORY: what a ticket is about, in up to two levels. It decides the team, the priority and the SLA.
public class WorkCategory : AuditableEntity
{
    public int CategoryId { get; set; }
    public int WorkDomainId { get; set; }
    public int? ParentCategoryId { get; set; }   // null = top level
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public int? DefaultTeamId { get; set; }   // new tickets go to this team
    public int? DefaultPriorityId { get; set; }
    public int? SlaPolicyId { get; set; }   // null = the default policy of the domain
    public bool IsConfidential { get; set; }
    public bool IsActive { get; set; } = true;

    public WorkDomain WorkDomain { get; set; } = null!;
    public WorkCategory? ParentCategory { get; set; }
    public Team? DefaultTeam { get; set; }
    public DomainPriority? DefaultPriority { get; set; }
    public SlaPolicy? SlaPolicy { get; set; }
    public ICollection<WorkCategory> SubCategories { get; set; } = new List<WorkCategory>();
}
