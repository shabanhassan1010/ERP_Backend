using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Organisation;

// Table HR_COMPANY: the companies of the group.
public class Company : AuditableEntity
{
    public int CompanyId { get; set; }
    public string Code { get; set; } = string.Empty;   // e.g. HO, ALX
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public int? ParentCompanyId { get; set; }          // null = top company of the group
    public bool IsActive { get; set; } = true;         // deactivate, never delete

    public Company? ParentCompany { get; set; }
    public ICollection<Company> SubCompanies { get; set; } = new List<Company>();
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    public ICollection<Department> Departments { get; set; } = new List<Department>();
    public ICollection<Employee> Employees { get; set; } = new List<Employee>();
}
