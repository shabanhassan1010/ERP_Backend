using ErpSystem.Domain.Models.Common;

namespace ErpSystem.Domain.Models.Organisation;

// Table HR_BRANCH: the sites of a company.
public class Branch : AuditableEntity
{
    public int BranchId { get; set; }
    public int CompanyId { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string? NameAr { get; set; }
    public bool IsActive { get; set; } = true;

    public Company Company { get; set; } = null!;   // null!: required, EF Core fills it
    public ICollection<Department> Departments { get; set; } = new List<Department>();
}
