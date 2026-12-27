using ErpSystem.Domain.Models.Common;
using ErpSystem.Domain.Models.Organisation;
using ErpSystem.Domain.Models.WorkItems;

namespace ErpSystem.Domain.Models.Collaboration;

// Table WORK_ITEM_ATTACHMENT: files on an item or on one of its comments. The file itself is a DOCUMENT.
public class WorkItemAttachment : AuditableEntity
{
    public long AttachmentId { get; set; }
    public long WorkItemId { get; set; }
    public long? CommentId { get; set; }
    public long DocumentId { get; set; }
    public int UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; }

    public WorkItem WorkItem { get; set; } = null!;
    public WorkItemComment? Comment { get; set; }
    public Document Document { get; set; } = null!;
    public Employee UploadedByEmployee { get; set; } = null!;
}
