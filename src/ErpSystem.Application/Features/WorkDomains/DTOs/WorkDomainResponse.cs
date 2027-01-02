using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.WorkDomains.DTOs;

// One row of the list: a department that offers a service.
public class WorkDomainResponse
{
    public int WorkDomainId { get; set; }
    public string Code { get; set; } = string.Empty;   // the first part of every ticket number. Never changes
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public bool IsActive { get; set; }   // false = closed: nobody can send it a ticket
    public bool TicketsEnabled { get; set; }
    public bool TasksEnabled { get; set; }
    public bool ProjectsEnabled { get; set; }
    public bool EvaluationEnabled { get; set; }
    public bool AllowSelfClaim { get; set; }
    public bool RequireReassignReason { get; set; }
}

// One department, with its people and what is still missing.
public class WorkDomainDetailsResponse : WorkDomainResponse
{
    public List<WorkDomainStaffResponse> Staff { get; set; } = [];   // only those of today
    public List<ChecklistItemResponse> Checklist { get; set; } = [];
    public bool CanEdit { get; set; }        // the name and the switches: the system admin
    public bool CanEditStaff { get; set; }   // the system admin, and the manager of the department
}

public class WorkDomainStaffResponse
{
    public int WorkDomainStaffId { get; set; }
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string JobTitleName { get; set; } = string.Empty;
    public WorkDomainRole Role { get; set; }
}

public class PossibleStaffResponse
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string JobTitleName { get; set; } = string.Empty;
}

public class ChecklistItemResponse
{
    public string Key { get; set; } = string.Empty;   // a fixed word for the screen
    public string Text { get; set; } = string.Empty;
    public bool IsDone { get; set; }
}
