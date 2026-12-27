using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.WorkItems;

namespace ErpSystem.Domain.Models.Collaboration;

// Table WORK_ITEM_COMMENT: one comments table for tickets, tasks and projects.
public class WorkItemComment : AuditableEntity
{
    public long CommentId { get; set; }
    public long WorkItemId { get; set; }
    public Guid AuthorUserId { get; set; }
    public string Body { get; set; } = string.Empty;
    public CommentVisibility Visibility { get; set; }
    public CommentType CommentType { get; set; }
    public DateTime? EditedAt { get; set; }

    public WorkItem WorkItem { get; set; } = null!;
    public ApplicationUser Author { get; set; } = null!;
    public ICollection<WorkItemAttachment> Attachments { get; set; } = new List<WorkItemAttachment>();
}
