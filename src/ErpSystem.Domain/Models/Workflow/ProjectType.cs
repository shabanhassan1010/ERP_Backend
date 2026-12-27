using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Domain.Models.Workflow;

// Table PROJECT_TYPE: kinds of project, per domain.
public class ProjectType : AuditableEntity
{
    public int ProjectTypeId { get; set; }
    public int WorkDomainId { get; set; }
    public string NameEn { get; set; } = string.Empty;

    public WorkDomain WorkDomain { get; set; } = null!;
}
