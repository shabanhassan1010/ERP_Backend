namespace ErpSystem.Domain.Enums;

// What kind of assignment it was.
public enum AssignmentType : byte
{
    Route = 1,
    Assign = 2,
    Reassign = 3,
    Claim = 4,
    ReturnToQueue = 5
}
