using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Workflow;

// Table REASON_ITEM: the reasons of a list.
public class ReasonItem : AuditableEntity
{
    public int ReasonItemId { get; set; }
    public int ReasonListId { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public bool RequiresText { get; set; }   // e.g. for "Other"
    public bool IsActive { get; set; } = true;

    public ReasonList ReasonList { get; set; } = null!;
}
