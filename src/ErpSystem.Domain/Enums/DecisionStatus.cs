namespace ErpSystem.Domain.Enums;

// The answer to an approval request.
public enum DecisionStatus : byte
{
    Pending = 0,
    Approved = 1,
    Rejected = 2
}
