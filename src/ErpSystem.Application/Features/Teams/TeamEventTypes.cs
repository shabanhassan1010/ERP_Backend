namespace ErpSystem.Application.Features.Teams;

// Saved in TEAM_EVENT.EventType. Never rename one: the old rows keep the old word. Who came and who went is in TEAM_MEMBER.
public static class TeamEventTypes
{
    public const string Created = "CREATED";
    public const string Renamed = "RENAMED";
    public const string Activated = "ACTIVATED";       // the first time, and again after DEACTIVATED
    public const string Deactivated = "DEACTIVATED";   // with the reason
    public const string KeyPersonChanged = "KEY_PERSON_CHANGED";
    public const string KeyPersonMissing = "KEY_PERSON_MISSING";
}
