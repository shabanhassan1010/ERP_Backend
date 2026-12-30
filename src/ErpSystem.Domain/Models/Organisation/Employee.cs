using ErpSystem.Domain.Enums;
using ErpSystem.Domain.Identity;
using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Organisation;

// Table HR_EMPLOYEE: one row per person.
public class Employee : AuditableEntity
{
    public int EmployeeId { get; set; }
    public string EmployeeCode { get; set; } = string.Empty;   // e.g. HO-IT-001. Made by the system
    public int CompanyId { get; set; }
    public int DepartmentId { get; set; }
    public int JobTitleId { get; set; }

    #region Reporting line
    // Copied from the job title. The database refuses a value that differs from the title.
    public PositionLevel PositionLevel { get; set; }

    // Who this person reports to, and the position of that person. Null only for the owner.
    public int? ManagerEmployeeId { get; set; }
    public PositionLevel? ManagerLevel { get; set; }

    // Calculated by SQL Server: CompanyId for a manager, else null. private set: the code can't write it.
    public int? OwnerCompanyId { get; private set; }
    #endregion

    public Guid? UserId { get; set; }   // the login. Null = this person has no login yet
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public string? Email { get; set; }
    public DateOnly? HireDate { get; set; }
    public bool IsActive { get; set; } = true;

    public Company Company { get; set; } = null!;
    public Department Department { get; set; } = null!;
    public JobTitle JobTitle { get; set; } = null!;
    public Employee? Manager { get; set; }
    public ApplicationUser? User { get; set; }
    public ICollection<Employee> DirectReports { get; set; } = new List<Employee>();
    public ICollection<EmployeeTransfer> Transfers { get; set; } = new List<EmployeeTransfer>();
    public ICollection<EmployeeExit> Exits { get; set; } = new List<EmployeeExit>();
    public ICollection<DepartmentRole> DepartmentRoles { get; set; } = new List<DepartmentRole>();
}