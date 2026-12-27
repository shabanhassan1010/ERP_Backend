namespace ErpSystem.Domain.Enums;

// Why a TEAM_MEMBER period ended.
public enum MembershipEndReason : byte
{
    Removed = 1,
    LeftDepartment = 2,
    Terminated = 3,
    RoleChanged = 4,
    TeamDeactivated = 5
}
