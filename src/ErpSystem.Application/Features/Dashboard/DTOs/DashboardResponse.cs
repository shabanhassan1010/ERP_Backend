using ErpSystem.Domain.Enums;

namespace ErpSystem.Application.Features.Dashboard.DTOs;

// Each part belongs to one kind of person. A part that is not yours is null. Somebody with two roles gets both parts.
public class DashboardResponse
{
    public DateOnly From { get; set; }   // joined and left are counted from the first day of this month
    public DateOnly To { get; set; }     // to today

    public LoginsDashboard? Logins { get; set; }             // SystemAdmin
    public List<CompanyDashboard>? Companies { get; set; }   // HrAdmin: every company
    public List<CompanyDashboard>? MyCompanies { get; set; } // an owner: their company first, then the companies under it
    public DepartmentDashboard? MyDepartment { get; set; }   // the manager of a department
    public PeopleDashboard? MyTeam { get; set; }             // a supervisor: only the people under them
}

public class LoginsDashboard
{
    public int Active { get; set; }
    public int Locked { get; set; }                    // 5 wrong passwords, for 5 minutes
    public int Disabled { get; set; }
    public int FirstPasswordNotChanged { get; set; }   // without the disabled ones
    public int EmployeesWithoutLogin { get; set; }
}

public class CompanyDashboard
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public List<DepartmentRow> Departments { get; set; } = [];

    // The sums of the departments.
    public int Employees => Departments.Sum(d => d.Employees);
    public int Joined => Departments.Sum(d => d.Joined);
    public int Left => Departments.Sum(d => d.Left);
    public int WithoutHireDate => Departments.Sum(d => d.WithoutHireDate);   // they can't be counted in Joined
    public int DepartmentsWithoutManager => Departments.Count(d => d.ManagerName is null);
}

public class DepartmentRow
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? ManagerName { get; set; }   // the owner, in the department where the owner sits. Null = nobody
    public int Supervisors { get; set; }
    public int Employees { get; set; }         // everybody who works there now, the manager and the supervisors too
    public int Joined { get; set; }            // hired, or came back
    public int Left { get; set; }
    public int MovedIn { get; set; }           // from another department, this month
    public int MovedOut { get; set; }
    public int WithoutHireDate { get; set; }
}

public class PeopleDashboard
{
    public List<PersonRow> People { get; set; } = [];     // everybody who works here now
    public List<ChangeRow> Joined { get; set; } = [];
    public List<ChangeRow> Left { get; set; } = [];
}

public class DepartmentDashboard : PeopleDashboard
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public List<ChangeRow> MovedIn { get; set; } = [];    // from another department, this month
    public List<ChangeRow> MovedOut { get; set; } = [];   // to another department, with the code they have there
}

public class PersonRow
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string JobTitleName { get; set; } = string.Empty;
    public PositionLevel PositionLevel { get; set; }
    public int? ManagerEmployeeId { get; set; }   // the screen draws who is under whom with it
    public string? ManagerName { get; set; }
}

public class ChangeRow
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
}
