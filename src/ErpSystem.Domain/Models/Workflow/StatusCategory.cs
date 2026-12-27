using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Workflow;

// Table LKP_STATUS_CATEGORY: the seven fixed categories that the code understands.
public class StatusCategory : AuditableEntity
{
    public StatusCategoryCode StatusCategoryId { get; set; }
    public string Code { get; set; } = string.Empty;
    public bool IsTerminal { get; set; }   // the item ends here
    public bool CountsAsOpen { get; set; }
}
