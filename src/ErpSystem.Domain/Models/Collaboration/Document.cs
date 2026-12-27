using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Collaboration;

// Table DOCUMENT: one store for all files.
public class Document : AuditableEntity
{
    public long DocumentId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string StoragePath { get; set; } = string.Empty;
}
