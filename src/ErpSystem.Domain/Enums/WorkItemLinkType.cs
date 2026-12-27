namespace ErpSystem.Domain.Enums;

// How two items are related.
public enum WorkItemLinkType : byte
{
    RelatesTo = 1,
    Duplicates = 2,
    CausedBy = 3,
    Blocks = 4
}
