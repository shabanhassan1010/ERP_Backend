using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Teams.DTOs;

// One row of the list of teams.
public class TeamResponse
{
    public int TeamId { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    // Both null = the team has no Key Person. An active team can lose the Key Person when they leave the department.
    public int? KeyPersonEmployeeId { get; set; }
    public string? KeyPersonName { get; set; }

    public int MemberCount { get; set; }   // the Key Person too
    public bool CanEdit { get; set; }      // true for the manager and the supervisors of the department. The screen shows its buttons with it
}

// One team, with its people.
public class TeamDetailsResponse : TeamResponse
{
    public List<TeamMemberResponse> Members { get; set; } = [];   // the Key Person first
}

public class TeamMemberResponse
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string JobTitleName { get; set; } = string.Empty;
    public bool IsKeyPerson { get; set; }
}

public class PossibleMemberResponse
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string JobTitleName { get; set; } = string.Empty;
    public PositionLevel PositionLevel { get; set; }
}
