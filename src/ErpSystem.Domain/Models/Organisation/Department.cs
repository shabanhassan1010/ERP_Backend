using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Organisation;

// Table HR_DEPARTMENT: the departments of each company.
public class Department : AuditableEntity
{
    public int DepartmentId { get; set; }
    public int CompanyId { get; set; }
    public int? BranchId { get; set; }             // null = not tied to a branch
    public int? DepartmentTypeId { get; set; }
    public string Code { get; set; } = string.Empty;   // e.g. IT, HR, OPS
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; } = true;

    // The last number given to an employee code of this department. It only goes up, so a code is never given twice.
    public int LastEmployeeNumber { get; set; }

    public Company Company { get; set; } = null!;
    public Branch? Branch { get; set; }
    public DepartmentType? DepartmentType { get; set; }
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
    public ICollection<DepartmentRole> DepartmentRoles { get; set; } = new List<DepartmentRole>();
}
