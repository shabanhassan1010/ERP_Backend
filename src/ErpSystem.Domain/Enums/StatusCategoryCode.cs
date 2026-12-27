namespace ErpSystem.Domain.Enums;

// The rows of LKP_STATUS_CATEGORY. The code always asks about these, never about the name of a status.
public enum StatusCategoryCode : byte
{
    New = 1,
    Open = 2,
    InProgress = 3,
    OnHold = 4,
    Resolved = 5,
    Closed = 6,
    Cancelled = 7
}
