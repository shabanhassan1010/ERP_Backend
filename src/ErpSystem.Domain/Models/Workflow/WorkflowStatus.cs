using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkDomains;

namespace ErpSystem.Domain.Models.Workflow;

// Table WORKFLOW_STATUS: each department's own status names. The screen shows the name, the code looks at the category.
public class WorkflowStatus : AuditableEntity
{
    public int StatusId { get; set; }
    public int WorkDomainId { get; set; }
    public ItemKind ItemKind { get; set; }
    public StatusCategoryCode StatusCategoryId { get; set; }   // can't change after saving. For another category, add a new status
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Color { get; set; }   // e.g. #1B66B0
    public int SortOrder { get; set; }   // order of the board columns
    public bool IsInitial { get; set; }   // where a new item starts. One per domain and kind
    public bool PausesSla { get; set; }
    public bool CountsAsHandlingTime { get; set; }
    public bool IsActive { get; set; } = true;

    public WorkDomain WorkDomain { get; set; } = null!;
    public StatusCategory StatusCategory { get; set; } = null!;
    public ICollection<WorkflowTransition> Transitions { get; set; } = new List<WorkflowTransition>();
}
